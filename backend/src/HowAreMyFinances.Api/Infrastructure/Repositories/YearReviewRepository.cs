using System.Text.Json;
using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Models;
using Microsoft.Extensions.Options;
using Npgsql;

namespace HowAreMyFinances.Api.Infrastructure.Repositories;

public sealed class YearReviewRepository : IYearReviewRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _connectionString;

    public YearReviewRepository(IOptions<SupabaseSettings> settings)
    {
        _connectionString = settings.Value.DbConnectionString;
    }

    public async Task<IReadOnlyList<int>> GetYearsAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            SELECT DISTINCT m.year
            FROM public.months m
            INNER JOIN public.expenses e ON e.month_id = m.id
            WHERE m.user_id = @userId AND e.user_id = @userId
            ORDER BY m.year DESC
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);

        await using var reader = await command.ExecuteReaderAsync();
        var years = new List<int>();
        while (await reader.ReadAsync())
            years.Add(reader.GetInt32(0));
        return years;
    }

    public async Task<YearReviewSource> GetSourceAsync(Guid userId, int year)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        var months = new List<YearReviewSourceMonth>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT m.year, m.month, m.salary + COALESCE(SUM(i.amount), 0)
            FROM public.months m
            LEFT JOIN public.incomes i ON i.month_id = m.id AND i.user_id = @userId
            WHERE m.user_id = @userId AND m.year IN (@year, @year - 1)
            GROUP BY m.id
            """,
            connection))
        {
            command.Parameters.AddWithValue("userId", userId);
            command.Parameters.AddWithValue("year", year);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                months.Add(new YearReviewSourceMonth(reader.GetInt32(0), reader.GetInt32(1), reader.GetDecimal(2)));
        }

        var expenses = new List<YearReviewSourceExpense>();
        await using (var command = new NpgsqlCommand(
            """
            SELECT m.year, m.month, c.id, c.name, e.item_name, e.vendor, e.amount, e.expense_date,
                   e.is_recurring_instance
            FROM public.expenses e
            INNER JOIN public.months m ON m.id = e.month_id
            INNER JOIN public.categories c ON c.id = e.category_id
            WHERE e.user_id = @userId AND m.year IN (@year, @year - 1)
            """,
            connection))
        {
            command.Parameters.AddWithValue("userId", userId);
            command.Parameters.AddWithValue("year", year);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                expenses.Add(new YearReviewSourceExpense(
                    Year: reader.GetInt32(0),
                    Month: reader.GetInt32(1),
                    CategoryId: reader.GetGuid(2),
                    CategoryName: reader.GetString(3),
                    ItemName: reader.GetString(4),
                    Vendor: reader.IsDBNull(5) ? null : reader.GetString(5),
                    Amount: reader.GetDecimal(6),
                    Date: reader.GetFieldValue<DateOnly>(7),
                    IsRecurring: reader.GetBoolean(8)));
            }
        }

        await using var currency = new NpgsqlCommand(
            "SELECT preferred_currency FROM public.profiles WHERE id = @userId", connection);
        currency.Parameters.AddWithValue("userId", userId);

        return new YearReviewSource(await currency.ExecuteScalarAsync() as string ?? "EUR", months, expenses);
    }

    public async Task<StoredYearReview?> GetStoredAsync(Guid userId, int year)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            SELECT request_body->>'facts', response_body::text
            FROM public.ai_jobs
            WHERE user_id = @userId AND job_type = @jobType AND status = 'completed'
              AND (request_body->'facts'->>'year')::int = @year
            ORDER BY created_at DESC
            LIMIT 1
            """,
            connection);
        AddJobParameters(command, userId, year);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new StoredYearReview(
            JsonSerializer.Deserialize<YearReviewFacts>(reader.GetString(0), JsonOptions)!,
            JsonSerializer.Deserialize<YearReviewNarrative>(reader.GetString(1), JsonOptions)!);
    }

    public async Task<Guid?> GetPendingJobIdAsync(Guid userId, int year)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // The processor's timeout is 2 minutes; a job pending for longer than 5 was lost.
        await using var command = new NpgsqlCommand(
            """
            SELECT id
            FROM public.ai_jobs
            WHERE user_id = @userId AND job_type = @jobType AND status = 'pending'
              AND created_at > now() - interval '5 minutes'
              AND (request_body->'facts'->>'year')::int = @year
            ORDER BY created_at DESC
            LIMIT 1
            """,
            connection);
        AddJobParameters(command, userId, year);

        return await command.ExecuteScalarAsync() as Guid?;
    }

    public async Task<int> CountRecentJobsAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            SELECT COUNT(*)::int
            FROM public.ai_jobs
            WHERE user_id = @userId AND job_type = @jobType AND created_at > now() - interval '24 hours'
            """,
            connection);
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("jobType", AiJobTypes.YearReview);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    private static void AddJobParameters(NpgsqlCommand command, Guid userId, int year)
    {
        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("jobType", AiJobTypes.YearReview);
        command.Parameters.AddWithValue("year", year);
    }
}
