using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Middleware;
using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Functions;

/// <summary>
/// Files attached to insurance policies. An upload takes three steps: Create hands out a URL, the app
/// puts the file there, and Complete makes the document visible.
/// </summary>
public static class InsuranceDocumentFunctions
{
    public static async Task<IResult> Create(
        HttpContext context,
        Guid id,
        CreateInsuranceDocumentRequest request,
        IInsuranceRepository insuranceRepository,
        IDocumentStorage documentStorage)
    {
        var validation = InsuranceDocumentEntity.Create(request.FileName, request.ContentType, request.SizeBytes);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var userId = context.GetUserId();
        await DeleteAbandonedAsync(userId, insuranceRepository, documentStorage);

        var (outcome, documentId) = await insuranceRepository.AddDocumentAsync(userId, id, validation.Value!);
        if (outcome == AddDocumentOutcome.PolicyNotFound)
            return InsuranceFunctions.PolicyNotFound();
        if (outcome == AddDocumentOutcome.LimitReached)
            return Results.Conflict(new
            {
                error = $"A policy can have at most {InsuranceDocumentEntity.MaxPerPolicy} documents",
            });

        var uploadUrl = await documentStorage.CreateUploadUrlAsync(userId, documentId);
        if (!uploadUrl.IsSuccess)
        {
            await insuranceRepository.DeleteDocumentsAsync(userId, [documentId]);
            return StorageFailed();
        }

        return Results.Created(
            $"/v1/insurance/documents/{documentId}", new InsuranceDocumentUpload(documentId, uploadUrl.Value!));
    }

    public static async Task<IResult> Complete(
        HttpContext context,
        Guid id,
        IInsuranceRepository insuranceRepository,
        IDocumentStorage documentStorage)
    {
        var userId = context.GetUserId();
        if (!await insuranceRepository.OwnsDocumentAsync(userId, id))
            return DocumentNotFound();

        var size = await documentStorage.GetSizeAsync(userId, id);
        if (!size.IsSuccess)
            return StorageFailed();
        if (size.Value is null)
            return Results.Conflict(new { error = "The file has not been uploaded" });

        var document = await insuranceRepository.CompleteDocumentAsync(userId, id, size.Value.Value);
        return document is null ? DocumentNotFound() : Results.Ok(document);
    }

    /// <summary>The one operation here that is not limited to the owner: family members can open documents too.</summary>
    public static async Task<IResult> GetLink(
        HttpContext context,
        Guid id,
        IFamilyRepository familyRepository,
        IDocumentStorage documentStorage)
    {
        var document = await familyRepository.GetInsuranceDocumentAsync(context.GetUserId(), id);
        if (document is null)
            return DocumentNotFound();

        var links = await documentStorage.CreateLinksAsync(document);
        return links.IsSuccess
            ? Results.Ok(new InsuranceDocumentLink(links.Value!.Url, links.Value.DownloadUrl))
            : StorageFailed();
    }

    public static async Task<IResult> Delete(
        HttpContext context,
        Guid id,
        IInsuranceRepository insuranceRepository,
        IDocumentStorage documentStorage)
    {
        var userId = context.GetUserId();
        if (!await insuranceRepository.OwnsDocumentAsync(userId, id))
            return DocumentNotFound();

        var fileDeleted = await documentStorage.DeleteAsync(userId, [id]);
        if (!fileDeleted.IsSuccess)
            return StorageFailed();

        await insuranceRepository.DeleteDocumentsAsync(userId, [id]);
        return Results.NoContent();
    }

    internal static IResult StorageFailed() =>
        Results.Json(new { error = "File storage is not available. Please try again." },
            statusCode: StatusCodes.Status502BadGateway);

    private static IResult DocumentNotFound() => Results.NotFound(new { error = "Document not found" });

    /// <summary>Best effort: what cannot be deleted now is tried again on the next upload.</summary>
    private static async Task DeleteAbandonedAsync(
        Guid userId, IInsuranceRepository insuranceRepository, IDocumentStorage documentStorage)
    {
        var abandoned = await insuranceRepository.GetAbandonedDocumentIdsAsync(userId);
        if (abandoned.Count == 0) return;

        var filesDeleted = await documentStorage.DeleteAsync(userId, abandoned);
        if (filesDeleted.IsSuccess)
            await insuranceRepository.DeleteDocumentsAsync(userId, abandoned);
    }
}
