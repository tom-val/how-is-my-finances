using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Models;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace HowAreMyFinances.Api.Infrastructure.Repositories;

public sealed class InsuranceRepository : IInsuranceRepository
{
    /// <summary>What <see cref="ReadPolicy"/> expects, from insurance_policies p.</summary>
    internal const string PolicyColumns =
        "p.id, p.user_id, p.kind, p.name, p.insurer, p.policy_number, p.valid_until, p.yearly_cost, p.note, p.updated_at";

    /// <summary>What <see cref="ReadDocument"/> expects, from insurance_documents d.</summary>
    internal const string DocumentColumns = "d.policy_id, d.id, d.file_name, d.content_type, d.size_bytes";

    private readonly string _connectionString;

    public InsuranceRepository(IOptions<SupabaseSettings> settings)
    {
        _connectionString = settings.Value.DbConnectionString;
    }

    public async Task<InsurancePolicy> CreateAsync(Guid userId, InsurancePolicyEntity policy)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO public.insurance_policies AS p
                (user_id, kind, name, insurer, policy_number, valid_until, yearly_cost, note)
            VALUES (@userId, @kind, @name, @insurer, @policyNumber, @validUntil, @yearlyCost, @note)
            RETURNING {PolicyColumns}
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        AddPolicyParameters(command, policy);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return ReadPolicy(reader, NoDocuments);
    }

    public async Task<InsurancePolicy?> UpdateAsync(Guid userId, Guid id, InsurancePolicyEntity policy)
    {
        await using var connection = await OpenAsync();

        var documents = new List<(Guid PolicyId, InsuranceDocument Document)>();
        await using (var select = new NpgsqlCommand(
            $"""
            SELECT {DocumentColumns}
            FROM public.insurance_documents d
            WHERE d.policy_id = @id AND d.user_id = @userId AND d.uploaded_at IS NOT NULL
            ORDER BY d.created_at, d.id
            """,
            connection))
        {
            select.Parameters.AddWithValue("id", id);
            select.Parameters.AddWithValue("userId", userId);
            await using var documentReader = await select.ExecuteReaderAsync();
            while (await documentReader.ReadAsync())
                documents.Add(ReadDocument(documentReader));
        }

        await using var command = new NpgsqlCommand(
            $"""
            UPDATE public.insurance_policies AS p
            SET kind = @kind, name = @name, insurer = @insurer, policy_number = @policyNumber,
                valid_until = @validUntil, yearly_cost = @yearlyCost, note = @note
            WHERE p.id = @id AND p.user_id = @userId
            RETURNING {PolicyColumns}
            """,
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);
        AddPolicyParameters(command, policy);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? ReadPolicy(reader, documents.ToLookup(d => d.PolicyId, d => d.Document))
            : null;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            "DELETE FROM public.insurance_policies WHERE id = @id AND user_id = @userId", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<IReadOnlyList<Guid>?> GetDocumentIdsAsync(Guid userId, Guid policyId)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT ARRAY(SELECT d.id FROM public.insurance_documents d WHERE d.policy_id = p.id)
            FROM public.insurance_policies p
            WHERE p.id = @policyId AND p.user_id = @userId
            """,
            connection);
        command.Parameters.AddWithValue("policyId", policyId);
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteScalarAsync() as Guid[];
    }

    public async Task<(AddDocumentOutcome Outcome, Guid Id)> AddDocumentAsync(
        Guid userId, Guid policyId, InsuranceDocumentEntity document)
    {
        await using var connection = await OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        // The row lock makes simultaneous uploads count each other.
        await using (var lockPolicy = new NpgsqlCommand(
            "SELECT 1 FROM public.insurance_policies WHERE id = @policyId AND user_id = @userId FOR UPDATE",
            connection, transaction))
        {
            lockPolicy.Parameters.AddWithValue("policyId", policyId);
            lockPolicy.Parameters.AddWithValue("userId", userId);
            if (await lockPolicy.ExecuteScalarAsync() is null)
                return (AddDocumentOutcome.PolicyNotFound, Guid.Empty);
        }

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO public.insurance_documents (policy_id, user_id, file_name, content_type, size_bytes)
            SELECT @policyId, @userId, @fileName, @contentType, @sizeBytes
            WHERE (SELECT count(*) FROM public.insurance_documents WHERE policy_id = @policyId) < @maxPerPolicy
            RETURNING id
            """,
            connection, transaction);
        insert.Parameters.AddWithValue("policyId", policyId);
        insert.Parameters.AddWithValue("userId", userId);
        insert.Parameters.AddWithValue("fileName", document.FileName);
        insert.Parameters.AddWithValue("contentType", document.ContentType);
        insert.Parameters.AddWithValue("sizeBytes", document.SizeBytes);
        insert.Parameters.AddWithValue("maxPerPolicy", InsuranceDocumentEntity.MaxPerPolicy);
        if (await insert.ExecuteScalarAsync() is not Guid id)
            return (AddDocumentOutcome.LimitReached, Guid.Empty);

        await transaction.CommitAsync();
        return (AddDocumentOutcome.Added, id);
    }

    public async Task<bool> OwnsDocumentAsync(Guid userId, Guid documentId)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM public.insurance_documents WHERE id = @id AND user_id = @userId)", connection);
        command.Parameters.AddWithValue("id", documentId);
        command.Parameters.AddWithValue("userId", userId);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<InsuranceDocument?> CompleteDocumentAsync(Guid userId, Guid documentId, long sizeBytes)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            $"""
            UPDATE public.insurance_documents AS d
            SET uploaded_at = COALESCE(d.uploaded_at, now()), size_bytes = @sizeBytes
            WHERE d.id = @id AND d.user_id = @userId
            RETURNING {DocumentColumns}
            """,
            connection);
        command.Parameters.AddWithValue("id", documentId);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("sizeBytes", sizeBytes);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadDocument(reader).Document : null;
    }

    public async Task<IReadOnlyList<Guid>> GetAbandonedDocumentIdsAsync(Guid userId)
    {
        await using var connection = await OpenAsync();
        // Upload URLs live for two hours; a day leaves plenty of room.
        await using var command = new NpgsqlCommand(
            """
            SELECT ARRAY(
                SELECT id FROM public.insurance_documents
                WHERE user_id = @userId AND uploaded_at IS NULL AND created_at < now() - interval '1 day')
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        return (Guid[])(await command.ExecuteScalarAsync())!;
    }

    public async Task<int> DeleteDocumentsAsync(Guid userId, IReadOnlyList<Guid> documentIds)
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand(
            "DELETE FROM public.insurance_documents WHERE id = ANY(@ids) AND user_id = @userId", connection);
        command.Parameters.AddWithValue("ids", documentIds.ToArray());
        command.Parameters.AddWithValue("userId", userId);
        return await command.ExecuteNonQueryAsync();
    }

    internal static InsurancePolicy ReadPolicy(NpgsqlDataReader reader, ILookup<Guid, InsuranceDocument> documentsByPolicy)
    {
        var id = reader.GetGuid(0);
        return new InsurancePolicy(
            Id: id,
            UserId: reader.GetGuid(1),
            Kind: reader.GetString(2),
            Name: reader.GetString(3),
            Insurer: reader.GetString(4),
            PolicyNumber: reader.IsDBNull(5) ? null : reader.GetString(5),
            ValidUntil: reader.IsDBNull(6) ? null : reader.GetFieldValue<DateOnly>(6),
            YearlyCost: reader.IsDBNull(7) ? null : reader.GetDecimal(7),
            Note: reader.IsDBNull(8) ? null : reader.GetString(8),
            Documents: documentsByPolicy[id].ToList(),
            UpdatedAt: reader.GetDateTime(9));
    }

    internal static (Guid PolicyId, InsuranceDocument Document) ReadDocument(NpgsqlDataReader reader) =>
        (reader.GetGuid(0),
         new InsuranceDocument(
             Id: reader.GetGuid(1),
             FileName: reader.GetString(2),
             ContentType: reader.GetString(3),
             SizeBytes: reader.GetInt64(4)));

    private static readonly ILookup<Guid, InsuranceDocument> NoDocuments =
        Array.Empty<InsuranceDocument>().ToLookup(_ => Guid.Empty);

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static void AddPolicyParameters(NpgsqlCommand command, InsurancePolicyEntity policy)
    {
        command.Parameters.AddWithValue("kind", policy.Kind);
        command.Parameters.AddWithValue("name", policy.Name);
        command.Parameters.AddWithValue("insurer", policy.Insurer);
        command.Parameters.AddWithValue("policyNumber", NpgsqlDbType.Text, (object?)policy.PolicyNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("validUntil", NpgsqlDbType.Date, (object?)policy.ValidUntil ?? DBNull.Value);
        command.Parameters.AddWithValue("yearlyCost", NpgsqlDbType.Numeric, (object?)policy.YearlyCost ?? DBNull.Value);
        command.Parameters.AddWithValue("note", NpgsqlDbType.Text, (object?)policy.Note ?? DBNull.Value);
    }
}
