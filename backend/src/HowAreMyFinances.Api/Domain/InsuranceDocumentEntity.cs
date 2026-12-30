namespace HowAreMyFinances.Api.Domain;

/// <summary>
/// What the caller says about a file before uploading it. The storage bucket enforces the same size and
/// types on the file itself (see the savings_insurance migration).
/// </summary>
public sealed class InsuranceDocumentEntity
{
    public const int MaxPerPolicy = 5;
    private const long MaxSizeBytes = 10 * 1024 * 1024;
    private const int MaxFileNameLength = 200;

    private static readonly HashSet<string> ContentTypes = ["application/pdf", "image/jpeg", "image/png"];

    public string FileName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }

    private InsuranceDocumentEntity(string fileName, string contentType, long sizeBytes)
    {
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
    }

    public static Result<InsuranceDocumentEntity> Create(string? fileName, string? contentType, long sizeBytes)
    {
        var cleanName = new string((fileName ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (cleanName.Length == 0)
            return Result<InsuranceDocumentEntity>.Failure("File name is required");
        if (cleanName.Length > MaxFileNameLength)
            return Result<InsuranceDocumentEntity>.Failure($"File name must be at most {MaxFileNameLength} characters");

        if (contentType is null || !ContentTypes.Contains(contentType))
            return Result<InsuranceDocumentEntity>.Failure("Only PDF, JPEG and PNG files can be attached");

        if (sizeBytes <= 0)
            return Result<InsuranceDocumentEntity>.Failure("The file is empty");
        if (sizeBytes > MaxSizeBytes)
            return Result<InsuranceDocumentEntity>.Failure("The file must be at most 10 MB");

        return Result<InsuranceDocumentEntity>.Success(new InsuranceDocumentEntity(cleanName, contentType, sizeBytes));
    }
}
