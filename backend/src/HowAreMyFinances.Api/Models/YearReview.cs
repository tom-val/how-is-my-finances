namespace HowAreMyFinances.Api.Models;

public sealed record YearReviewMonth(int Month, decimal Total);

public sealed record YearReviewCategory(string Name, decimal Total, decimal Percent);

public sealed record YearReviewCategoryChange(string Name, decimal MonthlyAverage, decimal PreviousMonthlyAverage);

public sealed record YearReviewVendor(string Vendor, int Count, decimal Total);

public sealed record YearReviewPurchase(string ItemName, string? Vendor, decimal Amount, int Month);

/// <summary>Every figure in the review; see <see cref="Domain.YearReviewCalculator"/>.</summary>
public sealed record YearReviewFacts(
    int Year,
    string Currency,
    DateOnly ThroughDate,
    int MonthsCovered,
    decimal TotalSpent,
    int PurchaseCount,
    decimal MonthlyAverage,
    decimal? PreviousMonthlyAverage,
    decimal TotalIncome,
    decimal? SavedPercent,
    decimal RecurringTotal,
    decimal UnplannedTotal,
    IReadOnlyList<YearReviewMonth> Months,
    int? HighestMonth,
    int? LowestMonth,
    IReadOnlyList<YearReviewCategory> TopCategories,
    YearReviewCategoryChange? BiggestIncrease,
    YearReviewCategoryChange? BiggestDecrease,
    YearReviewVendor? FavouriteVendor,
    IReadOnlyList<YearReviewPurchase> BiggestPurchases,
    int? BusiestWeekday,
    int QuietDays
);

/// <summary>Written by the AI processor (backend/src/ai-processor, year_review).</summary>
public sealed record YearReviewNarrative(
    string Language,
    string? Emoji,
    string Title,
    string? Intro,
    string? Total,
    string? Categories,
    string? Months,
    string? Vendor,
    string? Purchases,
    string? Planned,
    string? Changes,
    IReadOnlyList<string> Tips,
    string? Outro
);

public sealed record YearReviewResponse(
    IReadOnlyList<int> Years,
    YearReviewFacts? Facts,
    YearReviewNarrative? Narrative,
    bool IsOutdated,
    Guid? PendingJobId
);

public sealed record CreateYearReviewRequest(string? Language);

public sealed record CreateYearReviewResponse(Guid JobId);

/// <summary>ai_jobs.request_body. The processor leaves the income out of what it sends to OpenAI.</summary>
public sealed record YearReviewJobRequest(string Language, YearReviewFacts Facts);

/// <summary>A finished review: the figures it was written for and the text.</summary>
public sealed record StoredYearReview(YearReviewFacts Facts, YearReviewNarrative Narrative);
