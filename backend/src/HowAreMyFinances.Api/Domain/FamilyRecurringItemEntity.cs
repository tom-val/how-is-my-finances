namespace HowAreMyFinances.Api.Domain;

/// <summary>A monthly cost that exists only in the family overview; it never creates an expense.</summary>
public sealed class FamilyRecurringItemEntity
{
    private const int MaxItemNameLength = 100;
    private const decimal MaxAmount = 9_999_999_999.99m; // NUMERIC(12, 2)

    public string ItemName { get; }
    public decimal Amount { get; }
    public string? Priority { get; }

    private FamilyRecurringItemEntity(string itemName, decimal amount, string? priority)
    {
        ItemName = itemName;
        Amount = amount;
        Priority = priority;
    }

    public static Result<FamilyRecurringItemEntity> Create(string? itemName, decimal amount, string? priority)
    {
        var trimmedName = itemName?.Trim();
        if (string.IsNullOrEmpty(trimmedName))
            return Result<FamilyRecurringItemEntity>.Failure("Item name is required");

        if (trimmedName.Length > MaxItemNameLength)
            return Result<FamilyRecurringItemEntity>.Failure($"Item name must be at most {MaxItemNameLength} characters");

        // Rounded first: the column would turn 0.004 into 0, which it does not allow.
        var roundedAmount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (roundedAmount <= 0)
            return Result<FamilyRecurringItemEntity>.Failure("Amount must be greater than zero");

        if (roundedAmount > MaxAmount)
            return Result<FamilyRecurringItemEntity>.Failure("Amount is too large");

        if (priority is not null && !ExpensePriority.IsValid(priority))
            return Result<FamilyRecurringItemEntity>.Failure(ExpensePriority.InvalidError);

        return Result<FamilyRecurringItemEntity>.Success(
            new FamilyRecurringItemEntity(trimmedName, roundedAmount, priority));
    }
}
