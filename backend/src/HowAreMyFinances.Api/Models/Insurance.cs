namespace HowAreMyFinances.Api.Models;

public sealed record InsuranceDocument(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes
);

/// <param name="Documents">Only those whose file has arrived in storage.</param>
public sealed record InsurancePolicy(
    Guid Id,
    Guid UserId,
    string Kind,
    string Name,
    string Insurer,
    string? PolicyNumber,
    DateOnly? ValidUntil,
    decimal? YearlyCost,
    string? Note,
    IReadOnlyList<InsuranceDocument> Documents,
    DateTime UpdatedAt
);

public sealed record SaveInsurancePolicyRequest(
    string? Kind,
    string? Name,
    string? Insurer,
    string? PolicyNumber,
    DateOnly? ValidUntil,
    decimal? YearlyCost,
    string? Note
);

public sealed record CreateInsuranceDocumentRequest(
    string? FileName,
    string? ContentType,
    long SizeBytes
);

/// <param name="UploadUrl">Accepts one PUT of the file, without the API's own authorisation.</param>
public sealed record InsuranceDocumentUpload(Guid Id, string UploadUrl);

/// <param name="Url">Opens the file; works without signing in until it expires.</param>
/// <param name="DownloadUrl">The same file, served as a download under its original name.</param>
public sealed record InsuranceDocumentLink(string Url, string DownloadUrl);
