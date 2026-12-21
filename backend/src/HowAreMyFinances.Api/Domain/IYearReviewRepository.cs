using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Domain;

public interface IYearReviewRepository
{
    /// <summary>Years with expenses, newest first.</summary>
    Task<IReadOnlyList<int>> GetYearsAsync(Guid userId);

    /// <summary>The months and expenses of the year and the one before it.</summary>
    Task<YearReviewSource> GetSourceAsync(Guid userId, int year);

    /// <summary>The newest completed review of the year.</summary>
    Task<StoredYearReview?> GetStoredAsync(Guid userId, int year);

    /// <summary>A job for the year that is still running, ignoring ones too old to ever finish.</summary>
    Task<Guid?> GetPendingJobIdAsync(Guid userId, int year);

    /// <summary>How many reviews the user has asked for in the last 24 hours, whatever the year.</summary>
    Task<int> CountRecentJobsAsync(Guid userId);
}
