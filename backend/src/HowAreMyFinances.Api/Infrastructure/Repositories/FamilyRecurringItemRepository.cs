using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Models;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace HowAreMyFinances.Api.Infrastructure.Repositories;

public sealed class FamilyRecurringItemRepository : IFamilyRecurringItemRepository
{
    private readonly string _connectionString;

    public FamilyRecurringItemRepository(IOptions<SupabaseSettings> settings)
    {
        _connectionString = settings.Value.DbConnectionString;
    }

    public async Task<FamilyRecurringExpense> CreateAsync(Guid userId, FamilyRecurringItemEntity item)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO public.family_recurring_items (user_id, item_name, amount, priority)
            VALUES (@userId, @itemName, @amount, @priority)
            RETURNING id
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        AddItemParameters(command, item);

        return ToModel((Guid)(await command.ExecuteScalarAsync())!, userId, item);
    }

    public async Task<FamilyRecurringExpense?> UpdateAsync(Guid userId, Guid id, FamilyRecurringItemEntity item)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            UPDATE public.family_recurring_items
            SET item_name = @itemName, amount = @amount, priority = @priority
            WHERE id = @id AND user_id = @userId
            """,
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);
        AddItemParameters(command, item);

        return await command.ExecuteNonQueryAsync() > 0 ? ToModel(id, userId, item) : null;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "DELETE FROM public.family_recurring_items WHERE id = @id AND user_id = @userId", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("userId", userId);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    private static FamilyRecurringExpense ToModel(Guid id, Guid userId, FamilyRecurringItemEntity item) =>
        new(id, userId, item.ItemName, item.Amount, DayOfMonth: null, CategoryName: null, item.Priority, IsCustom: true);

    private static void AddItemParameters(NpgsqlCommand command, FamilyRecurringItemEntity item)
    {
        command.Parameters.AddWithValue("itemName", item.ItemName);
        command.Parameters.AddWithValue("amount", item.Amount);
        command.Parameters.AddWithValue("priority", NpgsqlDbType.Text, (object?)item.Priority ?? DBNull.Value);
    }
}
