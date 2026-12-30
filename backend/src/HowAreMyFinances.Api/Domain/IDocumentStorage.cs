namespace HowAreMyFinances.Api.Domain;

/// <summary>Where a document's file is: under its owner, who is not always the caller.</summary>
public sealed record StoredDocument(Guid OwnerId, Guid Id, string FileName);

public sealed record DocumentLinks(string Url, string DownloadUrl);

/// <summary>The private bucket for insurance documents. Callers check who may do what.</summary>
public interface IDocumentStorage
{
    /// <summary>A URL that accepts one PUT of the file.</summary>
    Task<Result<string>> CreateUploadUrlAsync(Guid ownerId, Guid documentId);

    /// <summary>Links that work for a few minutes for anyone who has them.</summary>
    Task<Result<DocumentLinks>> CreateLinksAsync(StoredDocument document);

    /// <summary>The size of the stored file; null when there is none.</summary>
    Task<Result<long?>> GetSizeAsync(Guid ownerId, Guid documentId);

    /// <summary>Files that do not exist count as deleted.</summary>
    Task<Result<bool>> DeleteAsync(Guid ownerId, IReadOnlyList<Guid> documentIds);

    /// <summary>Everything stored for the user, whether or not the database knows about it.</summary>
    Task<Result<bool>> DeleteAllAsync(Guid ownerId);
}
