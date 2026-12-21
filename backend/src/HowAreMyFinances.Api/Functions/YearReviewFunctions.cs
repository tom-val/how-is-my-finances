using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Middleware;
using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Functions;

public static class YearReviewFunctions
{
    /// <summary>Each review is a paid AI call; this is far above what anyone needs.</summary>
    public const int MaxReviewsPerDay = 10;

    private static readonly string[] Languages = ["en", "lt"];

    public static async Task<IResult> Get(
        HttpContext context,
        int year,
        IYearReviewRepository repository,
        TimeProvider timeProvider)
    {
        var userId = context.GetUserId();
        var years = await repository.GetYearsAsync(userId);
        var current = await GetCurrentFactsAsync(repository, timeProvider, userId, year);
        if (current is null)
            return Results.Ok(new YearReviewResponse(years, null, null, false, null));

        var stored = await repository.GetStoredAsync(userId, year);
        var pendingJobId = await repository.GetPendingJobIdAsync(userId, year);

        return Results.Ok(new YearReviewResponse(
            years,
            // The text quotes figures, so it is shown with the ones it was written for.
            stored?.Facts ?? current,
            stored?.Narrative,
            stored is not null && YearReviewCalculator.HasChanged(stored.Facts, current),
            pendingJobId));
    }

    public static async Task<IResult> Create(
        HttpContext context,
        int year,
        CreateYearReviewRequest request,
        IYearReviewRepository repository,
        IAiJobDispatcher aiJobDispatcher,
        TimeProvider timeProvider)
    {
        if (!Languages.Contains(request.Language))
            return Results.BadRequest(new { error = "language must be en or lt" });

        var userId = context.GetUserId();

        if (await repository.GetPendingJobIdAsync(userId, year) is { } pendingJobId)
            return Results.Accepted(value: new CreateYearReviewResponse(pendingJobId));

        if (await repository.CountRecentJobsAsync(userId) >= MaxReviewsPerDay)
            return Results.Json(new { error = "Too many reviews today, try again tomorrow" }, statusCode: 429);

        var facts = await GetCurrentFactsAsync(repository, timeProvider, userId, year);
        if (facts is null)
            return Results.NotFound(new { error = "No expenses in this year" });

        var jobId = await aiJobDispatcher.DispatchAsync(
            userId, AiJobTypes.YearReview, new YearReviewJobRequest(request.Language!, facts));

        return jobId is null
            ? Results.Json(new { error = "The review could not be started" }, statusCode: 503)
            : Results.Accepted(value: new CreateYearReviewResponse(jobId.Value));
    }

    private static async Task<YearReviewFacts?> GetCurrentFactsAsync(
        IYearReviewRepository repository, TimeProvider timeProvider, Guid userId, int year)
    {
        var source = await repository.GetSourceAsync(userId, year);
        return YearReviewCalculator.Calculate(
            source, year, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
    }
}
