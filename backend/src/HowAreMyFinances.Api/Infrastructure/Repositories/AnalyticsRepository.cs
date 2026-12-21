using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Models;
using Microsoft.Extensions.Options;
using Npgsql;

namespace HowAreMyFinances.Api.Infrastructure.Repositories;

public sealed class AnalyticsRepository : IAnalyticsRepository
{
    private readonly string _connectionString;

    public AnalyticsRepository(IOptions<SupabaseSettings> settings)
    {
        _connectionString = settings.Value.DbConnectionString;
    }

    public async Task<AnalyticsResponse> GetAnalyticsAsync(
        Guid userId, int startYear, int startMonth, int endYear, int endMonth,
        bool excludeRecurring = false)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        var categoryTotals = await GetCategoryTotalsAsync(
            connection, userId, startYear, startMonth, endYear, endMonth, excludeRecurring);
        var vendorTotals = await GetVendorTotalsAsync(
            connection, userId, startYear, startMonth, endYear, endMonth, excludeRecurring);
        var topExpenses = await GetTopExpensesAsync(
            connection, userId, startYear, startMonth, endYear, endMonth, excludeRecurring);

        var monthlyTotals = await GetMonthlyTotalsAsync(
            connection, userId, startYear, startMonth, endYear, endMonth, excludeRecurring);

        return new AnalyticsResponse(categoryTotals, vendorTotals, topExpenses, monthlyTotals);
    }

    private static async Task<IReadOnlyList<CategoryTotal>> GetCategoryTotalsAsync(
        NpgsqlConnection connection, Guid userId, int startYear, int startMonth, int endYear, int endMonth,
        bool excludeRecurring)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT c.id, c.name, COALESCE(SUM(e.amount), 0) AS total
            FROM public.expenses e
            INNER JOIN public.categories c ON c.id = e.category_id
            INNER JOIN public.months m ON m.id = e.month_id
            WHERE e.user_id = @userId
              AND (m.year > @startYear OR (m.year = @startYear AND m.month >= @startMonth))
              AND (m.year < @endYear OR (m.year = @endYear AND m.month <= @endMonth))
              AND (NOT @excludeRecurring OR NOT e.is_recurring_instance)
            GROUP BY c.id, c.name
            ORDER BY total DESC
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("startYear", startYear);
        command.Parameters.AddWithValue("startMonth", startMonth);
        command.Parameters.AddWithValue("endYear", endYear);
        command.Parameters.AddWithValue("endMonth", endMonth);
        command.Parameters.AddWithValue("excludeRecurring", excludeRecurring);

        await using var reader = await command.ExecuteReaderAsync();
        var results = new List<CategoryTotal>();

        while (await reader.ReadAsync())
        {
            results.Add(new CategoryTotal(
                CategoryId: reader.GetGuid(0),
                CategoryName: reader.GetString(1),
                Total: reader.GetDecimal(2)));
        }

        return results;
    }

    private static async Task<IReadOnlyList<VendorTotal>> GetVendorTotalsAsync(
        NpgsqlConnection connection, Guid userId, int startYear, int startMonth, int endYear, int endMonth,
        bool excludeRecurring)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT e.vendor, COALESCE(SUM(e.amount), 0) AS total, COUNT(*) AS count
            FROM public.expenses e
            INNER JOIN public.months m ON m.id = e.month_id
            WHERE e.user_id = @userId
              AND e.vendor IS NOT NULL AND e.vendor != ''
              AND (m.year > @startYear OR (m.year = @startYear AND m.month >= @startMonth))
              AND (m.year < @endYear OR (m.year = @endYear AND m.month <= @endMonth))
              AND (NOT @excludeRecurring OR NOT e.is_recurring_instance)
            GROUP BY e.vendor
            ORDER BY total DESC
            LIMIT 20
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("startYear", startYear);
        command.Parameters.AddWithValue("startMonth", startMonth);
        command.Parameters.AddWithValue("endYear", endYear);
        command.Parameters.AddWithValue("endMonth", endMonth);
        command.Parameters.AddWithValue("excludeRecurring", excludeRecurring);

        await using var reader = await command.ExecuteReaderAsync();
        var results = new List<VendorTotal>();

        while (await reader.ReadAsync())
        {
            results.Add(new VendorTotal(
                Vendor: reader.GetString(0),
                Total: reader.GetDecimal(1),
                Count: reader.GetInt32(2)));
        }

        return results;
    }

    private static async Task<IReadOnlyList<ExpenseSummary>> GetTopExpensesAsync(
        NpgsqlConnection connection, Guid userId, int startYear, int startMonth, int endYear, int endMonth,
        bool excludeRecurring)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT e.id, e.item_name, e.amount, e.vendor, c.name, e.expense_date
            FROM public.expenses e
            INNER JOIN public.categories c ON c.id = e.category_id
            INNER JOIN public.months m ON m.id = e.month_id
            WHERE e.user_id = @userId
              AND (m.year > @startYear OR (m.year = @startYear AND m.month >= @startMonth))
              AND (m.year < @endYear OR (m.year = @endYear AND m.month <= @endMonth))
              AND (NOT @excludeRecurring OR NOT e.is_recurring_instance)
            ORDER BY e.amount DESC
            LIMIT 20
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("startYear", startYear);
        command.Parameters.AddWithValue("startMonth", startMonth);
        command.Parameters.AddWithValue("endYear", endYear);
        command.Parameters.AddWithValue("endMonth", endMonth);
        command.Parameters.AddWithValue("excludeRecurring", excludeRecurring);

        return await ReadExpenseSummariesAsync(command);
    }

    private static async Task<IReadOnlyList<MonthlyTotal>> GetMonthlyTotalsAsync(
        NpgsqlConnection connection, Guid userId, int startYear, int startMonth, int endYear, int endMonth,
        bool excludeRecurring)
    {
        // The recurring filter belongs in the join, so a month left without expenses still shows as 0.
        await using var command = new NpgsqlCommand(
            """
            SELECT m.year, m.month, COALESCE(SUM(e.amount), 0) AS total
            FROM public.months m
            LEFT JOIN public.expenses e ON e.month_id = m.id
              AND e.user_id = @userId
              AND (NOT @excludeRecurring OR NOT e.is_recurring_instance)
            WHERE m.user_id = @userId
              AND (m.year > @startYear OR (m.year = @startYear AND m.month >= @startMonth))
              AND (m.year < @endYear OR (m.year = @endYear AND m.month <= @endMonth))
            GROUP BY m.year, m.month
            ORDER BY m.year, m.month
            """,
            connection);

        command.Parameters.AddWithValue("userId", userId);
        command.Parameters.AddWithValue("startYear", startYear);
        command.Parameters.AddWithValue("startMonth", startMonth);
        command.Parameters.AddWithValue("endYear", endYear);
        command.Parameters.AddWithValue("endMonth", endMonth);
        command.Parameters.AddWithValue("excludeRecurring", excludeRecurring);

        await using var reader = await command.ExecuteReaderAsync();
        var results = new List<MonthlyTotal>();

        while (await reader.ReadAsync())
        {
            results.Add(new MonthlyTotal(
                Year: reader.GetInt32(0),
                Month: reader.GetInt32(1),
                Total: reader.GetDecimal(2)));
        }

        return results;
    }

    public async Task<IReadOnlyList<ExpenseSummary>> GetFilteredExpensesAsync(
        Guid userId, int startYear, int startMonth, int endYear, int endMonth,
        Guid? categoryId = null, string? vendor = null, bool excludeRecurring = false)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        var whereClauses = new List<string>
        {
            "e.user_id = @userId",
            "(m.year > @startYear OR (m.year = @startYear AND m.month >= @startMonth))",
            "(m.year < @endYear OR (m.year = @endYear AND m.month <= @endMonth))",
            "(NOT @excludeRecurring OR NOT e.is_recurring_instance)"
        };
        var parameters = new List<NpgsqlParameter>
        {
            new("userId", userId),
            new("startYear", startYear),
            new("startMonth", startMonth),
            new("endYear", endYear),
            new("endMonth", endMonth),
            new("excludeRecurring", excludeRecurring)
        };

        if (categoryId.HasValue)
        {
            whereClauses.Add("e.category_id = @categoryId");
            parameters.Add(new NpgsqlParameter("categoryId", categoryId.Value));
        }

        if (vendor is not null)
        {
            whereClauses.Add("e.vendor = @vendor");
            parameters.Add(new NpgsqlParameter("vendor", vendor));
        }

        var sql = $"""
            SELECT e.id, e.item_name, e.amount, e.vendor, c.name, e.expense_date
            FROM public.expenses e
            INNER JOIN public.categories c ON c.id = e.category_id
            INNER JOIN public.months m ON m.id = e.month_id
            WHERE {string.Join(" AND ", whereClauses)}
            ORDER BY e.amount DESC
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters.ToArray());

        return await ReadExpenseSummariesAsync(command);
    }

    private static async Task<IReadOnlyList<ExpenseSummary>> ReadExpenseSummariesAsync(NpgsqlCommand command)
    {
        await using var reader = await command.ExecuteReaderAsync();
        var results = new List<ExpenseSummary>();

        while (await reader.ReadAsync())
        {
            results.Add(new ExpenseSummary(
                Id: reader.GetGuid(0),
                ItemName: reader.GetString(1),
                Amount: reader.GetDecimal(2),
                Vendor: reader.IsDBNull(3) ? null : reader.GetString(3),
                CategoryName: reader.GetString(4),
                ExpenseDate: reader.GetFieldValue<DateOnly>(5)));
        }

        return results;
    }
}
