namespace HowAreMyFinances.Api.Models;

public sealed record RecurringExpense(
    Guid Id,
    Guid UserId,
    Guid CategoryId,
    string ItemName,
    decimal Amount,
    string? Vendor,
    string? Comment,
    int DayOfMonth,
    bool IsActive,
    bool IsManual,
    string? Priority,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public sealed record RecurringExpenseWithCategory(
    Guid Id,
    Guid UserId,
    Guid CategoryId,
    string ItemName,
    decimal Amount,
    string? Vendor,
    string? Comment,
    int DayOfMonth,
    bool IsActive,
    bool IsManual,
    string? Priority,
    bool ShowInFamily,
    string CategoryName,
    string? CategoryIcon,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public sealed record CreateRecurringExpenseRequest(
    string ItemName,
    decimal Amount,
    Guid CategoryId,
    string? Vendor,
    string? Comment,
    int DayOfMonth,
    bool IsManual = false,
    string? Priority = null,
    bool ShowInFamily = true
);

public sealed record UpdateRecurringExpenseRequest(
    string? ItemName,
    decimal? Amount,
    Guid? CategoryId,
    string? Vendor,
    string? Comment,
    int? DayOfMonth,
    bool? IsActive,
    bool? IsManual,
    string? Priority = null,
    bool? ShowInFamily = null
);
