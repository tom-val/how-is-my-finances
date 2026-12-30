namespace HowAreMyFinances.Api.Models;

public sealed record FamilyMember(
    Guid UserId,
    string? DisplayName,
    bool IsMe
);

/// <summary>
/// A member's recurring expense, or an item that exists only in the family overview (IsCustom), which
/// has no day and no category.
/// </summary>
public sealed record FamilyRecurringExpense(
    Guid Id,
    Guid UserId,
    string ItemName,
    decimal Amount,
    int? DayOfMonth,
    string? CategoryName,
    string? Priority,
    bool IsCustom
);

public sealed record SavingsEntry(
    Guid Id,
    Guid UserId,
    string Kind,
    string Institution,
    decimal? Amount,
    string? Note,
    DateTime UpdatedAt
);

/// <param name="HiddenRecurringExpenses">The caller's own only: nobody learns what the other keeps out.</param>
public sealed record FamilyOverview(
    IReadOnlyList<FamilyMember> Members,
    IReadOnlyList<FamilyRecurringExpense> RecurringExpenses,
    IReadOnlyList<FamilyRecurringExpense> HiddenRecurringExpenses,
    IReadOnlyList<SavingsEntry> Savings,
    IReadOnlyList<InsurancePolicy> Insurance
);

public sealed record FamilyInvite(string Code, DateTime ExpiresAt);

public sealed record JoinFamilyRequest(string? Code);

public sealed record UpdatePriorityRequest(string? Priority);

public sealed record SaveFamilyRecurringItemRequest(
    string? ItemName,
    decimal Amount,
    string? Priority
);

public sealed record SaveSavingsEntryRequest(
    string? Kind,
    string? Institution,
    decimal? Amount,
    string? Note
);
