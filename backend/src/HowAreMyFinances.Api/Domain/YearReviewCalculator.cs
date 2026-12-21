using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Domain;

public sealed record YearReviewSourceMonth(int Year, int Month, decimal Income);

public sealed record YearReviewSourceExpense(
    int Year,
    int Month,
    Guid CategoryId,
    string CategoryName,
    string ItemName,
    string? Vendor,
    decimal Amount,
    DateOnly Date,
    bool IsRecurring
);

public sealed record YearReviewSource(
    string Currency,
    IReadOnlyList<YearReviewSourceMonth> Months,
    IReadOnlyList<YearReviewSourceExpense> Expenses
);

/// <summary>
/// Works out the figures of a year review. They all come from here: the AI only writes text around
/// them, so the review can't contain an amount nobody spent.
/// </summary>
public static class YearReviewCalculator
{
    private const int TopCategoryCount = 5;
    private const int BiggestPurchaseCount = 3;

    // Averages of one or two months say more about those months than about the year.
    private const int MinMonthsToCompare = 3;

    /// <summary>Null when the year has no expenses.</summary>
    public static YearReviewFacts? Calculate(YearReviewSource source, int year, DateOnly today)
    {
        // Months can be created ahead of time, already filled with recurring expenses.
        bool HasStarted(int y, int m) => (y, m).CompareTo((today.Year, today.Month)) <= 0;

        var months = source.Months.Where(m => m.Year == year && HasStarted(m.Year, m.Month)).ToList();
        var expenses = source.Expenses.Where(e => e.Year == year && HasStarted(e.Year, e.Month)).ToList();
        if (expenses.Count == 0)
            return null;

        var unplanned = expenses.Where(e => !e.IsRecurring).ToList();
        var totalSpent = expenses.Sum(e => e.Amount);
        var totalIncome = months.Sum(m => m.Income);

        var previousMonthCount = source.Months.Count(m => m.Year == year - 1);
        var previousExpenses = source.Expenses.Where(e => e.Year == year - 1).ToList();
        var canCompare = months.Count >= MinMonthsToCompare
            && previousMonthCount >= MinMonthsToCompare
            && previousExpenses.Count > 0;
        var changes = canCompare
            ? CompareCategories(expenses, months.Count, previousExpenses, previousMonthCount)
            : [];

        var monthTotals = months
            .Select(m => new YearReviewMonth(m.Month, expenses.Where(e => e.Month == m.Month).Sum(e => e.Amount)))
            .OrderBy(m => m.Month)
            .ToList();
        // The month still running would nearly always win as the cheapest.
        var finished = monthTotals.Where(m => year < today.Year || m.Month < today.Month).ToList();

        var yearEnd = new DateOnly(year, 12, 31);
        var throughDate = today < yearEnd ? today : yearEnd;

        return new YearReviewFacts(
            Year: year,
            Currency: source.Currency,
            ThroughDate: throughDate,
            MonthsCovered: months.Count,
            TotalSpent: totalSpent,
            PurchaseCount: expenses.Count,
            MonthlyAverage: Average(totalSpent, months.Count),
            PreviousMonthlyAverage: canCompare
                ? Average(previousExpenses.Sum(e => e.Amount), previousMonthCount)
                : null,
            TotalIncome: totalIncome,
            SavedPercent: totalIncome > 0 ? Percent(totalIncome - totalSpent, totalIncome) : null,
            RecurringTotal: totalSpent - unplanned.Sum(e => e.Amount),
            UnplannedTotal: unplanned.Sum(e => e.Amount),
            Months: monthTotals,
            HighestMonth: finished.Count >= 2 ? finished.MaxBy(m => m.Total)!.Month : null,
            LowestMonth: finished.Count >= 2 ? finished.MinBy(m => m.Total)!.Month : null,
            TopCategories: expenses
                .GroupBy(e => e.CategoryId)
                .Select(g => (Name: g.First().CategoryName, Total: g.Sum(e => e.Amount)))
                .OrderByDescending(c => c.Total)
                .Take(TopCategoryCount)
                .Select(c => new YearReviewCategory(c.Name, c.Total, Percent(c.Total, totalSpent)))
                .ToList(),
            BiggestIncrease: changes
                .Where(c => c.MonthlyAverage > c.PreviousMonthlyAverage)
                .MaxBy(c => c.MonthlyAverage - c.PreviousMonthlyAverage),
            BiggestDecrease: changes
                .Where(c => c.MonthlyAverage < c.PreviousMonthlyAverage)
                .MaxBy(c => c.PreviousMonthlyAverage - c.MonthlyAverage),
            FavouriteVendor: unplanned
                .Where(e => !string.IsNullOrWhiteSpace(e.Vendor))
                .GroupBy(e => e.Vendor!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new YearReviewVendor(g.Key, g.Count(), g.Sum(e => e.Amount)))
                .OrderByDescending(v => v.Count)
                .ThenByDescending(v => v.Total)
                .FirstOrDefault(),
            BiggestPurchases: unplanned
                .OrderByDescending(e => e.Amount)
                .Take(BiggestPurchaseCount)
                .Select(e => new YearReviewPurchase(e.ItemName, e.Vendor, e.Amount, e.Month))
                .ToList(),
            BusiestWeekday: unplanned.Count == 0
                ? null
                : unplanned
                    .GroupBy(e => e.Date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)e.Date.DayOfWeek)
                    .MaxBy(g => g.Sum(e => e.Amount))!.Key,
            QuietDays: CountQuietDays(months, unplanned, throughDate));
    }

    /// <summary>Whether the figures a review was written for no longer match the current ones.</summary>
    public static bool HasChanged(YearReviewFacts stored, YearReviewFacts current) =>
        stored.TotalSpent != current.TotalSpent
        || stored.TotalIncome != current.TotalIncome
        || stored.PurchaseCount != current.PurchaseCount;

    private static List<YearReviewCategoryChange> CompareCategories(
        List<YearReviewSourceExpense> expenses, int monthCount,
        List<YearReviewSourceExpense> previousExpenses, int previousMonthCount)
    {
        var current = expenses.ToLookup(e => e.CategoryId);
        var previous = previousExpenses.ToLookup(e => e.CategoryId);

        return current.Select(g => g.Key).Union(previous.Select(g => g.Key))
            .Select(id => new YearReviewCategoryChange(
                current[id].Concat(previous[id]).First().CategoryName,
                Average(current[id].Sum(e => e.Amount), monthCount),
                Average(previous[id].Sum(e => e.Amount), previousMonthCount)))
            .ToList();
    }

    private static int CountQuietDays(
        List<YearReviewSourceMonth> months, List<YearReviewSourceExpense> unplanned, DateOnly throughDate)
    {
        var spendingDays = unplanned.Select(e => e.Date).ToHashSet();
        return months
            .SelectMany(m => Enumerable.Range(1, DateTime.DaysInMonth(m.Year, m.Month))
                .Select(day => new DateOnly(m.Year, m.Month, day)))
            .Count(day => day <= throughDate && !spendingDays.Contains(day));
    }

    private static decimal Average(decimal total, int count) => Math.Round(total / count, 2);

    private static decimal Percent(decimal part, decimal whole) => Math.Round(part / whole * 100, 1);
}
