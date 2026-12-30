using System.Data;
using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Models;
using Microsoft.Extensions.Options;
using Npgsql;

namespace HowAreMyFinances.Api.Infrastructure.Repositories;

/// <summary>
/// The only place where one user's data is read or changed on behalf of another. Every cross-member
/// statement carries <see cref="VisibleUserIds"/> itself instead of relying on an earlier check.
/// </summary>
public sealed class FamilyRepository : IFamilyRepository
{
    // The caller plus everyone in the caller's family, derived only from @userId.
    private const string VisibleUserIds =
        """
        SELECT @userId
        UNION
        SELECT other.user_id
        FROM public.family_members me
        INNER JOIN public.family_members other ON other.family_id = me.family_id
        WHERE me.user_id = @userId
        """;

    // Arbitrary, but must stay the same: identifies the lock taken by LockMembershipAsync.
    private const long MembershipLockKey = 20261221000001;

    private readonly string _connectionString;

    public FamilyRepository(IOptions<SupabaseSettings> settings)
    {
        _connectionString = settings.Value.DbConnectionString;
    }

    public async Task<FamilyOverview> GetOverviewAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // One snapshot, so the lists agree on who is in the family.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead);

        var members = await ReadAllAsync(connection, transaction, userId,
            $"""
            SELECT v.user_id, NULLIF(btrim(p.display_name), '')
            FROM ({VisibleUserIds}) AS v(user_id)
            LEFT JOIN public.profiles p ON p.id = v.user_id
            LEFT JOIN public.family_members m ON m.user_id = v.user_id
            ORDER BY (v.user_id = @userId) DESC, m.joined_at, v.user_id
            """,
            reader => new FamilyMember(
                UserId: reader.GetGuid(0),
                DisplayName: reader.IsDBNull(1) ? null : reader.GetString(1),
                IsMe: reader.GetGuid(0) == userId));

        var recurringExpenses = await ReadAllAsync(connection, transaction, userId,
            $"""
            SELECT r.id, r.user_id, r.item_name, r.amount, r.day_of_month, c.name, r.priority, false AS is_custom
            FROM public.recurring_expenses r
            INNER JOIN public.categories c ON c.id = r.category_id
            WHERE r.is_active AND r.show_in_family AND r.user_id IN ({VisibleUserIds})
            UNION ALL
            SELECT i.id, i.user_id, i.item_name, i.amount, NULL, NULL, i.priority, true
            FROM public.family_recurring_items i
            WHERE i.user_id IN ({VisibleUserIds})
            ORDER BY day_of_month, item_name, id
            """,
            ReadRecurringExpense);

        // The caller's own only, so that hiding something does not tell the other member about it.
        var hiddenRecurringExpenses = await ReadAllAsync(connection, transaction, userId,
            """
            SELECT r.id, r.user_id, r.item_name, r.amount, r.day_of_month, c.name, r.priority, false
            FROM public.recurring_expenses r
            INNER JOIN public.categories c ON c.id = r.category_id
            WHERE r.is_active AND NOT r.show_in_family AND r.user_id = @userId
            ORDER BY r.item_name, r.id
            """,
            ReadRecurringExpense);

        var savings = await ReadAllAsync(connection, transaction, userId,
            $"""
            SELECT s.id, s.user_id, s.kind, s.institution, s.amount, s.note, s.updated_at
            FROM public.savings_entries s
            WHERE s.user_id IN ({VisibleUserIds})
            ORDER BY s.kind, s.institution, s.id
            """,
            SavingsRepository.ReadSavingsEntry);

        var documents = await ReadAllAsync(connection, transaction, userId,
            $"""
            SELECT {InsuranceRepository.DocumentColumns}
            FROM public.insurance_documents d
            WHERE d.uploaded_at IS NOT NULL AND d.user_id IN ({VisibleUserIds})
            ORDER BY d.created_at, d.id
            """,
            InsuranceRepository.ReadDocument);
        var documentsByPolicy = documents.ToLookup(d => d.PolicyId, d => d.Document);

        // The next one to run out first; those without a date last.
        var insurance = await ReadAllAsync(connection, transaction, userId,
            $"""
            SELECT {InsuranceRepository.PolicyColumns}
            FROM public.insurance_policies p
            WHERE p.user_id IN ({VisibleUserIds})
            ORDER BY p.valid_until NULLS LAST, p.name, p.id
            """,
            reader => InsuranceRepository.ReadPolicy(reader, documentsByPolicy));

        await transaction.CommitAsync();
        return new FamilyOverview(members, recurringExpenses, hiddenRecurringExpenses, savings, insurance);
    }

    public async Task<FamilyInvite?> CreateInviteAsync(Guid userId, string code)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await LockMembershipAsync(connection, transaction);

        var familyId = await GetFamilyIdAsync(connection, transaction, userId);
        if (familyId is null)
        {
            await using var createFamily = new NpgsqlCommand(
                "INSERT INTO public.families DEFAULT VALUES RETURNING id", connection, transaction);
            familyId = (Guid)(await createFamily.ExecuteScalarAsync())!;
            await AddMemberAsync(connection, transaction, familyId.Value, userId);
        }
        else if (await HasOtherMembersAsync(connection, transaction, familyId.Value, userId))
        {
            // Joining uses up the invite, so refusing a new one here is what caps a family at two.
            return null;
        }

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO public.family_invites (family_id, code, created_by, expires_at)
            VALUES (@familyId, @code, @userId, now() + interval '7 days')
            ON CONFLICT (family_id) DO UPDATE
            SET code = EXCLUDED.code, created_by = EXCLUDED.created_by,
                expires_at = EXCLUDED.expires_at, created_at = now()
            RETURNING expires_at
            """,
            connection, transaction);
        command.Parameters.AddWithValue("familyId", familyId.Value);
        command.Parameters.AddWithValue("code", code);
        command.Parameters.AddWithValue("userId", userId);
        var expiresAt = (DateTime)(await command.ExecuteScalarAsync())!;

        await transaction.CommitAsync();
        return new FamilyInvite(code, expiresAt);
    }

    public async Task<JoinFamilyResult> JoinAsync(Guid userId, string code)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await LockMembershipAsync(connection, transaction);

        // Every early return below rolls back, so a refused attempt does not use up the invite.
        await using var consumeInvite = new NpgsqlCommand(
            """
            DELETE FROM public.family_invites
            WHERE code = @code AND expires_at > now()
            RETURNING family_id
            """,
            connection, transaction);
        consumeInvite.Parameters.AddWithValue("code", code);
        if (await consumeInvite.ExecuteScalarAsync() is not Guid invitedFamilyId)
            return JoinFamilyResult.InvalidCode;

        var currentFamilyId = await GetFamilyIdAsync(connection, transaction, userId);
        if (currentFamilyId == invitedFamilyId)
            return JoinFamilyResult.OwnCode;

        if (currentFamilyId is not null)
        {
            // Matches only a family where the caller is alone; their membership cascades with it.
            await using var deleteOwnFamily = new NpgsqlCommand(
                """
                DELETE FROM public.families f
                WHERE f.id = @familyId
                  AND NOT EXISTS (
                      SELECT 1 FROM public.family_members m
                      WHERE m.family_id = f.id AND m.user_id <> @userId)
                """,
                connection, transaction);
            deleteOwnFamily.Parameters.AddWithValue("familyId", currentFamilyId.Value);
            deleteOwnFamily.Parameters.AddWithValue("userId", userId);
            if (await deleteOwnFamily.ExecuteNonQueryAsync() == 0)
                return JoinFamilyResult.AlreadyInSharedFamily;
        }

        await AddMemberAsync(connection, transaction, invitedFamilyId, userId);
        await transaction.CommitAsync();
        return JoinFamilyResult.Joined;
    }

    public async Task<bool> LeaveAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var left = await LeaveAsync(connection, transaction, userId);
        await transaction.CommitAsync();
        return left;
    }

    public async Task<bool> UpdatePriorityAsync(Guid userId, Guid itemId, string priority)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            $"""
            WITH expense AS (
                UPDATE public.recurring_expenses
                SET priority = @priority
                WHERE id = @id AND user_id IN ({VisibleUserIds}) AND (show_in_family OR user_id = @userId)
                RETURNING id
            ), custom_item AS (
                UPDATE public.family_recurring_items
                SET priority = @priority
                WHERE id = @id AND user_id IN ({VisibleUserIds})
                RETURNING id
            )
            SELECT EXISTS (SELECT 1 FROM expense UNION ALL SELECT 1 FROM custom_item)
            """,
            connection);
        command.Parameters.AddWithValue("id", itemId);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("priority", priority);

        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<StoredDocument?> GetInsuranceDocumentAsync(Guid userId, Guid documentId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            $"""
            SELECT d.user_id, d.id, d.file_name
            FROM public.insurance_documents d
            WHERE d.id = @id AND d.uploaded_at IS NOT NULL AND d.user_id IN ({VisibleUserIds})
            """,
            connection);
        command.Parameters.AddWithValue("id", documentId);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new StoredDocument(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2))
            : null;
    }

    /// <summary>
    /// Removes the user from their family and deletes the family when nobody is left. An invite the
    /// user created goes with their membership (foreign key cascade). Also used by account deletion.
    /// </summary>
    internal static async Task<bool> LeaveAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid userId)
    {
        await LockMembershipAsync(connection, transaction);

        await using var deleteMembership = new NpgsqlCommand(
            "DELETE FROM public.family_members WHERE user_id = @userId RETURNING family_id",
            connection, transaction);
        deleteMembership.Parameters.AddWithValue("userId", userId);
        if (await deleteMembership.ExecuteScalarAsync() is not Guid familyId)
            return false;

        await using var deleteEmptyFamily = new NpgsqlCommand(
            """
            DELETE FROM public.families f
            WHERE f.id = @familyId
              AND NOT EXISTS (SELECT 1 FROM public.family_members m WHERE m.family_id = f.id)
            """,
            connection, transaction);
        deleteEmptyFamily.Parameters.AddWithValue("familyId", familyId);
        await deleteEmptyFamily.ExecuteNonQueryAsync();
        return true;
    }

    /// <summary>
    /// Serialises every membership change until the transaction ends. They are rare and short, and row
    /// locks alone would miss someone joining a family in the moment its last member leaves it.
    /// </summary>
    private static async Task LockMembershipAsync(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        await using var command = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(@key)", connection, transaction);
        command.Parameters.AddWithValue("key", MembershipLockKey);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<Guid?> GetFamilyIdAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, Guid userId)
    {
        await using var command = new NpgsqlCommand(
            "SELECT family_id FROM public.family_members WHERE user_id = @userId", connection, transaction);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteScalarAsync() as Guid?;
    }

    private static async Task<bool> HasOtherMembersAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, Guid familyId, Guid userId)
    {
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM public.family_members WHERE family_id = @familyId AND user_id <> @userId)",
            connection, transaction);
        command.Parameters.AddWithValue("familyId", familyId);
        command.Parameters.AddWithValue("userId", userId);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    private static async Task AddMemberAsync(
        NpgsqlConnection connection, NpgsqlTransaction transaction, Guid familyId, Guid userId)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO public.family_members (user_id, family_id) VALUES (@userId, @familyId)",
            connection, transaction);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("familyId", familyId);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Expects id, user_id, item_name, amount, day_of_month, category name, priority, is_custom.</summary>
    private static FamilyRecurringExpense ReadRecurringExpense(NpgsqlDataReader reader) =>
        new(
            Id: reader.GetGuid(0),
            UserId: reader.GetGuid(1),
            ItemName: reader.GetString(2),
            Amount: reader.GetDecimal(3),
            DayOfMonth: reader.IsDBNull(4) ? null : reader.GetInt32(4),
            CategoryName: reader.IsDBNull(5) ? null : reader.GetString(5),
            Priority: reader.IsDBNull(6) ? null : reader.GetString(6),
            IsCustom: reader.GetBoolean(7));

    private static async Task<IReadOnlyList<T>> ReadAllAsync<T>(
        NpgsqlConnection connection, NpgsqlTransaction transaction, Guid userId,
        string sql, Func<NpgsqlDataReader, T> read)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync();
        var items = new List<T>();
        while (await reader.ReadAsync())
            items.Add(read(reader));
        return items;
    }
}
