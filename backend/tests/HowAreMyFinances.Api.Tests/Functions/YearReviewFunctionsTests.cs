using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Functions;
using HowAreMyFinances.Api.Models;
using HowAreMyFinances.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Functions;

public class YearReviewFunctionsTests
{
    private readonly IYearReviewRepository _repository = Substitute.For<IYearReviewRepository>();
    private readonly IAiJobDispatcher _dispatcher = Substitute.For<IAiJobDispatcher>();
    private readonly TestTimeProvider _time = new(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
    private readonly Guid _userId = Guid.NewGuid();

    public YearReviewFunctionsTests()
    {
        _repository.GetYearsAsync(_userId).Returns([2026]);
        SetSpent(100m);
    }

    private HttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Items["UserId"] = _userId;
        return context;
    }

    private void SetSpent(params decimal[] amounts) =>
        _repository.GetSourceAsync(_userId, 2026).Returns(Source(amounts));

    private static YearReviewSource Source(params decimal[] amounts) =>
        new("EUR", [new YearReviewSourceMonth(2026, 1, 1000m)],
            amounts.Select(a => new YearReviewSourceExpense(
                2026, 1, Guid.Empty, "Food", "Item", null, a, new DateOnly(2026, 1, 1), false)).ToList());

    private static StoredYearReview Stored(decimal spent) => new(
        YearReviewCalculator.Calculate(Source(spent), 2026, new DateOnly(2026, 12, 1))!,
        new YearReviewNarrative("lt", null, "Title", null, null, null, null, null, null, null, null, [], null));

    private async Task<YearReviewResponse> GetAsync() =>
        Assert.IsType<Ok<YearReviewResponse>>(
            await YearReviewFunctions.Get(CreateContext(), 2026, _repository, _time)).Value!;

    private Task<IResult> CreateAsync(string? language = "lt") =>
        YearReviewFunctions.Create(
            CreateContext(), 2026, new CreateYearReviewRequest(language), _repository, _dispatcher, _time);

    private static int StatusCode(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

    [Fact]
    public async Task Get_WithoutStoredReview_ReturnsCurrentFacts()
    {
        var review = await GetAsync();

        Assert.Equal(100m, review.Facts!.TotalSpent);
        Assert.Null(review.Narrative);
        Assert.False(review.IsOutdated);
    }

    [Fact]
    public async Task Get_WithChangedFigures_KeepsTheStoredOnesAndSaysSo()
    {
        _repository.GetStoredAsync(_userId, 2026).Returns(Stored(80m));

        var review = await GetAsync();

        Assert.Equal(80m, review.Facts!.TotalSpent);
        Assert.NotNull(review.Narrative);
        Assert.True(review.IsOutdated);
    }

    [Fact]
    public async Task Get_OnALaterDayWithTheSameFigures_IsNotOutdated()
    {
        _repository.GetStoredAsync(_userId, 2026).Returns(Stored(100m));

        Assert.False((await GetAsync()).IsOutdated);
    }

    [Fact]
    public async Task Get_WithoutExpenses_ReturnsNoFacts()
    {
        SetSpent();

        var review = await GetAsync();

        Assert.Null(review.Facts);
        Assert.Equal([2026], review.Years);
    }

    [Fact]
    public async Task Create_DispatchesJobWithFacts()
    {
        var jobId = Guid.NewGuid();
        _dispatcher.DispatchAsync(_userId, "year_review", Arg.Any<object>()).Returns(jobId);

        var result = await CreateAsync();

        Assert.Equal(jobId, Assert.IsType<Accepted<CreateYearReviewResponse>>(result).Value!.JobId);
        await _dispatcher.Received(1).DispatchAsync(_userId, "year_review",
            Arg.Is<object>(body => ((YearReviewJobRequest)body).Language == "lt"
                && ((YearReviewJobRequest)body).Facts.TotalSpent == 100m));
    }

    [Fact]
    public async Task Create_WhileOneIsRunning_ReturnsThatJob()
    {
        var jobId = Guid.NewGuid();
        _repository.GetPendingJobIdAsync(_userId, 2026).Returns(jobId);

        var result = await CreateAsync();

        Assert.Equal(jobId, Assert.IsType<Accepted<CreateYearReviewResponse>>(result).Value!.JobId);
        await _dispatcher.DidNotReceiveWithAnyArgs().DispatchAsync(default, default!, default!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("de")]
    public async Task Create_WithUnsupportedLanguage_ReturnsBadRequest(string? language)
    {
        Assert.Equal(400, StatusCode(await CreateAsync(language)));
    }

    [Fact]
    public async Task Create_OverDailyLimit_Returns429()
    {
        _repository.CountRecentJobsAsync(_userId).Returns(YearReviewFunctions.MaxReviewsPerDay);

        Assert.Equal(429, StatusCode(await CreateAsync()));
        await _dispatcher.DidNotReceiveWithAnyArgs().DispatchAsync(default, default!, default!);
    }

    [Fact]
    public async Task Create_WithoutExpenses_ReturnsNotFound()
    {
        SetSpent();

        Assert.Equal(404, StatusCode(await CreateAsync()));
    }

    [Fact]
    public async Task Create_WhenQueueFails_Returns503()
    {
        _dispatcher.DispatchAsync(_userId, "year_review", Arg.Any<object>()).Returns((Guid?)null);

        Assert.Equal(503, StatusCode(await CreateAsync()));
    }
}
