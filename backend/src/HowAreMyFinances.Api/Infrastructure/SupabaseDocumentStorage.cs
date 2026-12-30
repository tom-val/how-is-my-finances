using System.Text.Json;
using HowAreMyFinances.Api.Configuration;
using HowAreMyFinances.Api.Domain;
using Microsoft.Extensions.Options;

namespace HowAreMyFinances.Api.Infrastructure;

/// <summary>Calls the Supabase Storage API with the service role key. Files are stored at {owner}/{document}.</summary>
public sealed class SupabaseDocumentStorage : IDocumentStorage
{
    private const string Bucket = "insurance-documents";
    private const int LinkLifetimeSeconds = 5 * 60;
    private const int ListPageSize = 100;

    private readonly HttpClient _httpClient;
    private readonly string _serviceKey;
    private readonly ILogger<SupabaseDocumentStorage> _logger;

    public SupabaseDocumentStorage(
        HttpClient httpClient,
        IOptions<SupabaseSettings> settings,
        ILogger<SupabaseDocumentStorage> logger)
    {
        _httpClient = httpClient;
        _serviceKey = settings.Value.ServiceKey;
        _logger = logger;
    }

    public async Task<Result<string>> CreateUploadUrlAsync(Guid ownerId, Guid documentId)
    {
        var response = await SendAsync(HttpMethod.Post, $"object/upload/sign/{Bucket}/{PathOf(ownerId, documentId)}", new { });
        return response.IsSuccess
            ? Result<string>.Success(ToAbsolute(response.Value.GetProperty("url").GetString()!))
            : Result<string>.Failure(response.Error!);
    }

    public async Task<Result<DocumentLinks>> CreateLinksAsync(StoredDocument document)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            $"object/sign/{Bucket}/{PathOf(document.OwnerId, document.Id)}",
            new { expiresIn = LinkLifetimeSeconds });
        if (!response.IsSuccess)
            return Result<DocumentLinks>.Failure(response.Error!);

        var url = ToAbsolute(response.Value.GetProperty("signedURL").GetString()!);
        return Result<DocumentLinks>.Success(
            new DocumentLinks(url, $"{url}&download={Uri.EscapeDataString(document.FileName)}"));
    }

    public async Task<Result<long?>> GetSizeAsync(Guid ownerId, Guid documentId)
    {
        // Listing answers "no such file" with an empty list, where the info endpoint's status varies.
        var files = await ListAsync(ownerId, search: documentId.ToString());
        if (!files.IsSuccess)
            return Result<long?>.Failure(files.Error!);

        var file = files.Value!.FirstOrDefault(f => f.Name == documentId.ToString());
        return Result<long?>.Success(file?.SizeBytes);
    }

    public Task<Result<bool>> DeleteAsync(Guid ownerId, IReadOnlyList<Guid> documentIds) =>
        DeletePathsAsync(documentIds.Select(id => PathOf(ownerId, id)).ToList());

    public async Task<Result<bool>> DeleteAllAsync(Guid ownerId)
    {
        while (true)
        {
            var files = await ListAsync(ownerId);
            if (!files.IsSuccess)
                return Result<bool>.Failure(files.Error!);
            if (files.Value!.Count == 0)
                return Result<bool>.Success(true);

            var deleted = await SendAsync(HttpMethod.Delete, $"object/{Bucket}",
                new { prefixes = files.Value.Select(f => $"{ownerId}/{f.Name}") });
            if (!deleted.IsSuccess)
                return Result<bool>.Failure(deleted.Error!);

            // Nothing removed although files were listed: stop instead of asking forever.
            if (deleted.Value.GetArrayLength() == 0)
                return Result<bool>.Failure("Storage did not delete the listed files");
        }
    }

    private async Task<Result<bool>> DeletePathsAsync(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
            return Result<bool>.Success(true);

        var response = await SendAsync(HttpMethod.Delete, $"object/{Bucket}", new { prefixes = paths });
        return response.IsSuccess ? Result<bool>.Success(true) : Result<bool>.Failure(response.Error!);
    }

    private sealed record StoredFile(string Name, long SizeBytes);

    private async Task<Result<IReadOnlyList<StoredFile>>> ListAsync(Guid ownerId, string search = "")
    {
        var response = await SendAsync(HttpMethod.Post, $"object/list/{Bucket}",
            new { prefix = ownerId.ToString(), search, limit = ListPageSize });
        if (!response.IsSuccess)
            return Result<IReadOnlyList<StoredFile>>.Failure(response.Error!);

        var files = response.Value.EnumerateArray()
            .Select(f => new StoredFile(
                f.GetProperty("name").GetString()!,
                f.GetProperty("metadata").GetProperty("size").GetInt64()))
            .ToList();
        return Result<IReadOnlyList<StoredFile>>.Success(files);
    }

    private async Task<Result<JsonElement>> SendAsync(HttpMethod method, string path, object body)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.AddServiceKey(_serviceKey);

        try
        {
            using var response = await _httpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
                return Result<JsonElement>.Success(await response.Content.ReadFromJsonAsync<JsonElement>());

            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("Storage {Method} {Path} failed: {Status} {Body}", method, path, (int)response.StatusCode, error);
            return Result<JsonElement>.Failure($"Storage returned {(int)response.StatusCode}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Storage {Method} {Path} failed", method, path);
            return Result<JsonElement>.Failure("Storage could not be reached");
        }
    }

    private static string PathOf(Guid ownerId, Guid documentId) => $"{ownerId}/{documentId}";

    /// <summary>Signed URLs come back relative to the storage API, with a leading slash.</summary>
    private string ToAbsolute(string signedPath) =>
        new Uri(_httpClient.BaseAddress!, signedPath.TrimStart('/')).AbsoluteUri;
}
