namespace HowAreMyFinances.Api.Models;

public sealed record AnalyticsResponse(
    IReadOnlyList<CategoryTotal> CategoryTotals,
    IReadOnlyList<VendorTotal> VendorTotals,
    IReadOnlyList<ExpenseSummary> TopExpenses,
    IReadOnlyList<MonthlyTotal> MonthlyTotals
);

public sealed record ExpenseSummary(
    Guid Id,
    string ItemName,
    decimal Amount,
    string? Vendor,
    string CategoryName,
    DateOnly ExpenseDate
);

public sealed record CategoryTotal(
    Guid CategoryId,
    string CategoryName,
    decimal Total
);

public sealed record VendorTotal(
    string Vendor,
    decimal Total,
    int Count
);

public sealed record MonthlyTotal(
    int Year,
    int Month,
    decimal Total
);

public sealed record AnalyticsQuery(
    int StartYear, int StartMonth, int EndYear, int EndMonth, bool ExcludeRecurring = false)
{
    public static (AnalyticsQuery? Query, string? Error) TryParse(HttpContext context)
    {
        var query = context.Request.Query;

        if (!int.TryParse(query["startYear"], out var startYear) ||
            !int.TryParse(query["startMonth"], out var startMonth) ||
            !int.TryParse(query["endYear"], out var endYear) ||
            !int.TryParse(query["endMonth"], out var endMonth))
        {
            return (null, "startYear, startMonth, endYear, and endMonth query parameters are required");
        }

        if (startMonth < 1 || startMonth > 12 || endMonth < 1 || endMonth > 12)
        {
            return (null, "Month values must be between 1 and 12");
        }

        if (startYear < 2000 || startYear > 2100 || endYear < 2000 || endYear > 2100)
        {
            return (null, "Year values must be between 2000 and 2100");
        }

        if (startYear > endYear || (startYear == endYear && startMonth > endMonth))
        {
            return (null, "Start date must not be after end date");
        }

        // Optional: older app builds don't send it and expect every expense.
        var excludeRecurring = false;
        if (query.TryGetValue("excludeRecurring", out var excludeRecurringValue) &&
            !bool.TryParse(excludeRecurringValue, out excludeRecurring))
        {
            return (null, "excludeRecurring must be true or false");
        }

        return (new AnalyticsQuery(startYear, startMonth, endYear, endMonth, excludeRecurring), null);
    }
}
