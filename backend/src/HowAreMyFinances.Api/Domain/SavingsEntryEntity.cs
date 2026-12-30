namespace HowAreMyFinances.Api.Domain;

public sealed class SavingsEntryEntity
{
    private const int MaxInstitutionLength = 100;
    private const int MaxNoteLength = 500;
    private const decimal MaxAmount = 9_999_999_999.99m; // NUMERIC(12, 2)

    private static readonly HashSet<string> Kinds =
    [
        "bank_account",
        "deposit",
        "investment",
        "cash",
        "other",
        "pension_second_pillar",
        "pension_third_pillar",
        "child_fund",
    ];

    public string Kind { get; }
    public string Institution { get; }
    public decimal? Amount { get; }
    public string? Note { get; }

    private SavingsEntryEntity(string kind, string institution, decimal? amount, string? note)
    {
        Kind = kind;
        Institution = institution;
        Amount = amount;
        Note = note;
    }

    public static Result<SavingsEntryEntity> Create(string? kind, string? institution, decimal? amount, string? note)
    {
        if (kind is null || !Kinds.Contains(kind))
            return Result<SavingsEntryEntity>.Failure("Kind is not valid");

        var trimmedInstitution = institution?.Trim();
        if (string.IsNullOrEmpty(trimmedInstitution))
            return Result<SavingsEntryEntity>.Failure("Institution is required");

        if (trimmedInstitution.Length > MaxInstitutionLength)
            return Result<SavingsEntryEntity>.Failure($"Institution must be at most {MaxInstitutionLength} characters");

        if (amount < 0)
            return Result<SavingsEntryEntity>.Failure("Amount cannot be negative");

        if (amount > MaxAmount)
            return Result<SavingsEntryEntity>.Failure("Amount is too large");

        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote?.Length > MaxNoteLength)
            return Result<SavingsEntryEntity>.Failure($"Note must be at most {MaxNoteLength} characters");

        return Result<SavingsEntryEntity>.Success(
            new SavingsEntryEntity(kind, trimmedInstitution, amount, trimmedNote));
    }
}
