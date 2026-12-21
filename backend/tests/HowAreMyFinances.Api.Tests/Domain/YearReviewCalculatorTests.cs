using HowAreMyFinances.Api.Domain;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Domain;

public class YearReviewCalculatorTests
{
    private static readonly Guid Food = Guid.NewGuid();
    private static readonly Guid Travel = Guid.NewGuid();
    private static readonly DateOnly NextYear = new(2027, 1, 5);

    private static YearReviewSourceExpense Expense(
        int year, int month, int day, decimal amount, Guid? category = null, string? vendor = null, bool recurring = false) =>
        new(year, month, category ?? Food, (category ?? Food) == Food ? "Food" : "Travel",
            $"Item {amount}", vendor, amount, new DateOnly(year, month, day), recurring);

    private static YearReviewSource Source(
        IEnumerable<(int Year, int Month)> months, params YearReviewSourceExpense[] expenses) =>
        new("EUR", months.Select(m => new YearReviewSourceMonth(m.Year, m.Month, 1000m)).ToList(), expenses);

    private static IEnumerable<(int, int)> Months(int year, int count) =>
        Enumerable.Range(1, count).Select(m => (year, m));

    [Fact]
    public void Calculate_WithoutExpensesInYear_ReturnsNull()
    {
        var source = Source(Months(2026, 3), Expense(2025, 1, 1, 10m));

        Assert.Null(YearReviewCalculator.Calculate(source, 2026, NextYear));
    }

    [Fact]
    public void Calculate_TotalsAndSplitsRecurring()
    {
        var source = Source(Months(2026, 2),
            Expense(2026, 1, 1, 600m, recurring: true),
            Expense(2026, 1, 3, 100m, vendor: "Lidl"),
            Expense(2026, 2, 3, 300m, Travel, "Bolt"));

        var facts = YearReviewCalculator.Calculate(source, 2026, NextYear)!;

        Assert.Equal(1000m, facts.TotalSpent);
        Assert.Equal(500m, facts.MonthlyAverage);
        Assert.Equal(600m, facts.RecurringTotal);
        Assert.Equal(400m, facts.UnplannedTotal);
        Assert.Equal(2000m, facts.TotalIncome);
        Assert.Equal(50m, facts.SavedPercent);
        Assert.Equal((1, 2), (facts.HighestMonth, facts.LowestMonth));
        Assert.Equal(("Food", 700m, 70m), (facts.TopCategories[0].Name, facts.TopCategories[0].Total, facts.TopCategories[0].Percent));
        Assert.Equal([300m, 100m], facts.BiggestPurchases.Select(p => p.Amount));
        Assert.Equal(new DateOnly(2026, 12, 31), facts.ThroughDate);
        // 31 + 28 days, two of them with unplanned spending.
        Assert.Equal(57, facts.QuietDays);
    }

    [Fact]
    public void Calculate_CurrentYear_IgnoresFutureMonthsAndTheRunningMonthAsLowest()
    {
        var source = Source(Months(2026, 12),
            Expense(2026, 1, 2, 500m), Expense(2026, 2, 2, 400m), Expense(2026, 3, 2, 5m),
            Expense(2026, 4, 1, 900m, recurring: true));

        var facts = YearReviewCalculator.Calculate(source, 2026, new DateOnly(2026, 3, 10))!;

        Assert.Equal(3, facts.MonthsCovered);
        Assert.Equal(905m, facts.TotalSpent);
        Assert.Equal(2, facts.LowestMonth);
        Assert.Equal(new DateOnly(2026, 3, 10), facts.ThroughDate);
        // 31 + 28 + 10 days, three of them with spending.
        Assert.Equal(66, facts.QuietDays);
    }

    [Fact]
    public void Calculate_ComparesMonthlyAveragesOfUnequalYears()
    {
        var source = Source([.. Months(2025, 3), .. Months(2026, 6)],
            Expense(2025, 1, 1, 300m), Expense(2025, 1, 1, 90m, Travel),
            Expense(2026, 1, 1, 300m), Expense(2026, 1, 1, 600m, Travel));

        var facts = YearReviewCalculator.Calculate(source, 2026, NextYear)!;

        Assert.Equal(130m, facts.PreviousMonthlyAverage);
        Assert.Equal(("Travel", 100m, 30m),
            (facts.BiggestIncrease!.Name, facts.BiggestIncrease.MonthlyAverage, facts.BiggestIncrease.PreviousMonthlyAverage));
        Assert.Equal(("Food", 50m, 100m),
            (facts.BiggestDecrease!.Name, facts.BiggestDecrease.MonthlyAverage, facts.BiggestDecrease.PreviousMonthlyAverage));
    }

    [Fact]
    public void Calculate_WithTooFewMonthsLastYear_DoesNotCompare()
    {
        var source = Source([.. Months(2025, 2), .. Months(2026, 6)],
            Expense(2025, 1, 1, 300m), Expense(2026, 1, 1, 300m));

        var facts = YearReviewCalculator.Calculate(source, 2026, NextYear)!;

        Assert.Null(facts.PreviousMonthlyAverage);
        Assert.Null(facts.BiggestIncrease);
        Assert.Null(facts.BiggestDecrease);
    }

    [Fact]
    public void Calculate_FavouriteVendorIsTheMostVisited_WithoutRecurring()
    {
        // 3 and 10 January 2026 are Saturdays, 4 January a Sunday.
        var source = Source(Months(2026, 1),
            Expense(2026, 1, 1, 900m, vendor: "Bank", recurring: true),
            Expense(2026, 1, 1, 900m, vendor: "Bank", recurring: true),
            Expense(2026, 1, 1, 900m, vendor: "Bank", recurring: true),
            Expense(2026, 1, 3, 20m, vendor: "Lidl"),
            Expense(2026, 1, 10, 25m, vendor: "lidl "),
            Expense(2026, 1, 4, 200m, vendor: "IKEA"));

        var facts = YearReviewCalculator.Calculate(source, 2026, NextYear)!;

        Assert.Equal(("Lidl", 2, 45m), (facts.FavouriteVendor!.Vendor, facts.FavouriteVendor.Count, facts.FavouriteVendor.Total));
        Assert.Equal(7, facts.BusiestWeekday);
        Assert.Null(facts.HighestMonth);
    }

    [Fact]
    public void Calculate_WithoutIncome_HasNoSavedPercent()
    {
        var source = new YearReviewSource("EUR", [new YearReviewSourceMonth(2026, 1, 0m)], [Expense(2026, 1, 1, 10m)]);

        Assert.Null(YearReviewCalculator.Calculate(source, 2026, NextYear)!.SavedPercent);
    }
}
