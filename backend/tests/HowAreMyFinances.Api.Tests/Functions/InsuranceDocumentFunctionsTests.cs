using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Functions;
using HowAreMyFinances.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Functions;

public class InsuranceDocumentFunctionsTests
{
    private readonly IInsuranceRepository _repository = Substitute.For<IInsuranceRepository>();
    private readonly IFamilyRepository _familyRepository = Substitute.For<IFamilyRepository>();
    private readonly IDocumentStorage _storage = Substitute.For<IDocumentStorage>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _policyId = Guid.NewGuid();
    private readonly Guid _documentId = Guid.NewGuid();

    private static readonly CreateInsuranceDocumentRequest ValidRequest = new("polisas.pdf", "application/pdf", 1000);

    public InsuranceDocumentFunctionsTests()
    {
        _repository.GetAbandonedDocumentIdsAsync(_userId).Returns(Array.Empty<Guid>());
        _repository.OwnsDocumentAsync(_userId, _documentId).Returns(true);
    }

    private HttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Items["UserId"] = _userId;
        return context;
    }

    private static int GetStatusCode(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

    private Task<IResult> Create(CreateInsuranceDocumentRequest? request = null) =>
        InsuranceDocumentFunctions.Create(CreateContext(), _policyId, request ?? ValidRequest, _repository, _storage);

    private Task<IResult> Complete() =>
        InsuranceDocumentFunctions.Complete(CreateContext(), _documentId, _repository, _storage);

    private Task<IResult> Delete() =>
        InsuranceDocumentFunctions.Delete(CreateContext(), _documentId, _repository, _storage);

    private void AddReturns(AddDocumentOutcome outcome) =>
        _repository.AddDocumentAsync(_userId, _policyId, Arg.Any<InsuranceDocumentEntity>())
            .Returns((outcome, _documentId));

    [Fact]
    public async Task Create_ReturnsUploadUrl()
    {
        // Arrange
        AddReturns(AddDocumentOutcome.Added);
        _storage.CreateUploadUrlAsync(_userId, _documentId).Returns(Result<string>.Success("https://upload"));

        // Act
        var result = await Create();

        // Assert
        Assert.Equal(new InsuranceDocumentUpload(_documentId, "https://upload"),
            Assert.IsType<Created<InsuranceDocumentUpload>>(result).Value);
    }

    [Fact]
    public async Task Create_WithInvalidFile_ReturnsBadRequest()
    {
        Assert.Equal(400, GetStatusCode(await Create(ValidRequest with { ContentType = "text/html" })));
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Theory]
    [InlineData(AddDocumentOutcome.PolicyNotFound, 404)]
    [InlineData(AddDocumentOutcome.LimitReached, 409)]
    public async Task Create_WhenNotAdded_HandsOutNoUrl(AddDocumentOutcome outcome, int expectedStatus)
    {
        // Arrange
        AddReturns(outcome);

        // Act
        var result = await Create();

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
        await _storage.DidNotReceive().CreateUploadUrlAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
    }

    [Fact]
    public async Task Create_WhenStorageFails_TakesTheRowBack()
    {
        // Arrange
        AddReturns(AddDocumentOutcome.Added);
        _storage.CreateUploadUrlAsync(_userId, _documentId).Returns(Result<string>.Failure("boom"));

        // Act
        var result = await Create();

        // Assert
        Assert.Equal(502, GetStatusCode(result));
        await _repository.Received(1).DeleteDocumentsAsync(_userId,
            Arg.Is<IReadOnlyList<Guid>>(ids => ids.Single() == _documentId));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Create_CleansUpAbandonedUploads_KeepingRowsWhenFilesRemain(bool filesDeleted, int rowDeletes)
    {
        // Arrange
        Guid[] abandoned = [Guid.NewGuid()];
        _repository.GetAbandonedDocumentIdsAsync(_userId).Returns(abandoned);
        _storage.DeleteAsync(_userId, abandoned)
            .Returns(filesDeleted ? Result<bool>.Success(true) : Result<bool>.Failure("boom"));
        AddReturns(AddDocumentOutcome.Added);
        _storage.CreateUploadUrlAsync(_userId, _documentId).Returns(Result<string>.Success("https://upload"));

        // Act
        var result = await Create();

        // Assert
        Assert.Equal(201, GetStatusCode(result));
        await _repository.Received(rowDeletes).DeleteDocumentsAsync(_userId, abandoned);
    }

    [Fact]
    public async Task Complete_StoresActualSize()
    {
        // Arrange
        _storage.GetSizeAsync(_userId, _documentId).Returns(Result<long?>.Success(1234));
        _repository.CompleteDocumentAsync(_userId, _documentId, 1234)
            .Returns(new InsuranceDocument(_documentId, "polisas.pdf", "application/pdf", 1234));

        // Act
        var result = await Complete();

        // Assert
        Assert.Equal(1234, Assert.IsType<Ok<InsuranceDocument>>(result).Value!.SizeBytes);
    }

    [Fact]
    public async Task Complete_WithoutFile_ReturnsConflict()
    {
        // Arrange
        _storage.GetSizeAsync(_userId, _documentId).Returns(Result<long?>.Success(null));

        // Act
        var result = await Complete();

        // Assert
        Assert.Equal(409, GetStatusCode(result));
        await _repository.DidNotReceive().CompleteDocumentAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<long>());
    }

    [Fact]
    public async Task CompleteAndDelete_WhenNotOwned_ReturnNotFoundAndTouchNoFiles()
    {
        // Arrange
        _repository.OwnsDocumentAsync(_userId, _documentId).Returns(false);

        // Act and assert
        Assert.Equal(404, GetStatusCode(await Complete()));
        Assert.Equal(404, GetStatusCode(await Delete()));
        Assert.Empty(_storage.ReceivedCalls());
    }

    [Fact]
    public async Task GetLink_UsesTheOwnersPath_NotTheCallers()
    {
        // Arrange
        var partnersDocument = new StoredDocument(Guid.NewGuid(), _documentId, "polisas.pdf");
        _familyRepository.GetInsuranceDocumentAsync(_userId, _documentId).Returns(partnersDocument);
        _storage.CreateLinksAsync(partnersDocument)
            .Returns(Result<DocumentLinks>.Success(new DocumentLinks("https://open", "https://download")));

        // Act
        var result = await InsuranceDocumentFunctions.GetLink(CreateContext(), _documentId, _familyRepository, _storage);

        // Assert
        Assert.Equal(new InsuranceDocumentLink("https://open", "https://download"),
            Assert.IsType<Ok<InsuranceDocumentLink>>(result).Value);
    }

    [Fact]
    public async Task GetLink_WhenNotVisible_ReturnsNotFound()
    {
        // Arrange
        _familyRepository.GetInsuranceDocumentAsync(_userId, _documentId).Returns((StoredDocument?)null);

        // Act
        var result = await InsuranceDocumentFunctions.GetLink(CreateContext(), _documentId, _familyRepository, _storage);

        // Assert
        Assert.Equal(404, GetStatusCode(result));
        Assert.Empty(_storage.ReceivedCalls());
    }

    [Theory]
    [InlineData(true, 204, 1)]
    [InlineData(false, 502, 0)]
    public async Task Delete_RemovesRowOnlyAfterFile(bool fileDeleted, int expectedStatus, int rowDeletes)
    {
        // Arrange
        _storage.DeleteAsync(_userId, Arg.Any<IReadOnlyList<Guid>>())
            .Returns(fileDeleted ? Result<bool>.Success(true) : Result<bool>.Failure("boom"));

        // Act
        var result = await Delete();

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
        await _repository.Received(rowDeletes).DeleteDocumentsAsync(_userId, Arg.Any<IReadOnlyList<Guid>>());
    }
}
