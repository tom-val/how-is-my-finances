using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Models;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace HowAreMyFinances.Api.Infrastructure.Repositories;

public sealed class SavingsRepository : ISavingsRepository
{
    private readonly string _connectionString;

    public SavingsRepository(IOptions<SupabaseSettings> settings)
    {
        _connectionString = settings.Value.DbConnectionString;
    }

    public async Task<SavingsEntry> CreateAsync(Guid userId, SavingsEntryEntity entry)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO public.savings_entries (user_id, kind, institution, amount, note)
            VALUES (@userId, @kind, @institution, @amount, @note)
            RETURNING id, user_id, kind, institution, amount, note, updated_at
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        AddEntryParameters(command, entry);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return ReadSavingsEntry(reader);
    }

    public async Task<SavingsEntry?> UpdateAsync(Guid userId, Guid id, SavingsEntryEntity entry)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            UPDATE public.savings_entries
            SET kind = @kind, institution = @institution, amount = @amount, note = @note
            WHERE id = @id AND user_id = @userId
            RETURNING id, user_id, kind, institution, amount, note, updated_at
            """,
            connection);

        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);
        AddEntryParameters(command, entry);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadSavingsEntry(reader) : null;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "DELETE FROM public.savings_entries WHERE id = @id AND user_id = @userId", connection);

        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    /// <summary>Expects id, user_id, kind, institution, amount, note, updated_at in that order.</summary>
    internal static SavingsEntry ReadSavingsEntry(NpgsqlDataReader reader)
    {
        return new SavingsEntry(
            Id: reader.GetGuid(0),
            UserId: reader.GetGuid(1),
            Kind: reader.GetString(2),
            Institution: reader.GetString(3),
            Amount: reader.IsDBNull(4) ? null : reader.GetDecimal(4),
            Note: reader.IsDBNull(5) ? null : reader.GetString(5),
            UpdatedAt: reader.GetDateTime(6)
        );
    }

    private static void AddEntryParameters(NpgsqlCommand command, SavingsEntryEntity entry)
    {
        command.Parameters.AddWithValue("kind", entry.Kind);
        command.Parameters.AddWithValue("institution", entry.Institution);
        command.Parameters.AddWithValue("amount", NpgsqlDbType.Numeric, (object?)entry.Amount ?? DBNull.Value);
        command.Parameters.AddWithValue("note", NpgsqlDbType.Text, (object?)entry.Note ?? DBNull.Value);
    }
}
