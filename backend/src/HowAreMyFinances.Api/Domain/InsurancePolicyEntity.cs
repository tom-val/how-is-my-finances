namespace HowAreMyFinances.Api.Domain;

public sealed class InsurancePolicyEntity
{
    private const int MaxNameLength = 100;
    private const int MaxInsurerLength = 100;
    private const int MaxPolicyNumberLength = 50;
    private const int MaxNoteLength = 500;
    private const decimal MaxCost = 9_999_999_999.99m; // NUMERIC(12, 2)

    private static readonly HashSet<string> Kinds = ["car", "home", "travel", "health", "life", "other"];

    public string Kind { get; }
    public string Name { get; }
    public string Insurer { get; }
    public string? PolicyNumber { get; }
    public DateOnly? ValidUntil { get; }
    public decimal? YearlyCost { get; }
    public string? Note { get; }

    private InsurancePolicyEntity(
        string kind, string name, string insurer, string? policyNumber,
        DateOnly? validUntil, decimal? yearlyCost, string? note)
    {
        Kind = kind;
        Name = name;
        Insurer = insurer;
        PolicyNumber = policyNumber;
        ValidUntil = validUntil;
        YearlyCost = yearlyCost;
        Note = note;
    }

    public static Result<InsurancePolicyEntity> Create(
        string? kind, string? name, string? insurer, string? policyNumber,
        DateOnly? validUntil, decimal? yearlyCost, string? note)
    {
        if (kind is null || !Kinds.Contains(kind))
            return Result<InsurancePolicyEntity>.Failure("Kind is not valid");

        var trimmedName = TrimToNull(name);
        if (trimmedName is null)
            return Result<InsurancePolicyEntity>.Failure("Name is required");
        if (trimmedName.Length > MaxNameLength)
            return Result<InsurancePolicyEntity>.Failure($"Name must be at most {MaxNameLength} characters");

        var trimmedInsurer = TrimToNull(insurer);
        if (trimmedInsurer is null)
            return Result<InsurancePolicyEntity>.Failure("Insurer is required");
        if (trimmedInsurer.Length > MaxInsurerLength)
            return Result<InsurancePolicyEntity>.Failure($"Insurer must be at most {MaxInsurerLength} characters");

        var trimmedPolicyNumber = TrimToNull(policyNumber);
        if (trimmedPolicyNumber?.Length > MaxPolicyNumberLength)
            return Result<InsurancePolicyEntity>.Failure(
                $"Policy number must be at most {MaxPolicyNumberLength} characters");

        if (yearlyCost < 0)
            return Result<InsurancePolicyEntity>.Failure("Yearly cost cannot be negative");
        if (yearlyCost > MaxCost)
            return Result<InsurancePolicyEntity>.Failure("Yearly cost is too large");

        var trimmedNote = TrimToNull(note);
        if (trimmedNote?.Length > MaxNoteLength)
            return Result<InsurancePolicyEntity>.Failure($"Note must be at most {MaxNoteLength} characters");

        return Result<InsurancePolicyEntity>.Success(new InsurancePolicyEntity(
            kind, trimmedName, trimmedInsurer, trimmedPolicyNumber, validUntil, yearlyCost, trimmedNote));
    }

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
