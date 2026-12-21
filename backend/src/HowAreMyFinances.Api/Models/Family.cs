namespace HowAreMyFinances.Api.Models;

public sealed record FamilyMember(
    Guid UserId,
    string? DisplayName,
    bool IsMe
);

public sealed record FamilyRecurringExpense(
    Guid Id,
    Guid UserId,
    string ItemName,
    decimal Amount,
    int DayOfMonth,
    string CategoryName,
    string? Priority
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

public sealed record FamilyOverview(
    IReadOnlyList<FamilyMember> Members,
    IReadOnlyList<FamilyRecurringExpense> RecurringExpenses,
    IReadOnlyList<SavingsEntry> Savings
);

public sealed record FamilyInvite(string Code, DateTime ExpiresAt);

public sealed record JoinFamilyRequest(string? Code);

public sealed record UpdatePriorityRequest(string? Priority);

public sealed record SaveSavingsEntryRequest(
    string? Kind,
    string? Institution,
    decimal? Amount,
    string? Note
);
