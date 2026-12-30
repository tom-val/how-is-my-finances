using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Functions;
using HowAreMyFinances.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Functions;

public class InsuranceFunctionsTests
{
    private readonly IInsuranceRepository _repository = Substitute.For<IInsuranceRepository>();
    private readonly IDocumentStorage _storage = Substitute.For<IDocumentStorage>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _policyId = Guid.NewGuid();

    private static readonly SaveInsurancePolicyRequest ValidRequest =
        new("car", " Golf ", "ERGO", null, new DateOnly(2027, 5, 1), 320m, null);
    private static readonly SaveInsurancePolicyRequest InvalidRequest = ValidRequest with { Name = "" };

    private HttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Items["UserId"] = _userId;
        return context;
    }

    private static int GetStatusCode(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

    private InsurancePolicy CreateTestPolicy() =>
        new(_policyId, _userId, "car", "Golf", "ERGO", null, null, null, null, [], DateTime.UtcNow);

    private Task<IResult> Delete() => InsuranceFunctions.Delete(CreateContext(), _policyId, _repository, _storage);

    [Fact]
    public async Task Create_WithValidRequest_StoresTrimmedPolicy()
    {
        // Arrange
        _repository.CreateAsync(_userId, Arg.Any<InsurancePolicyEntity>()).Returns(CreateTestPolicy());

        // Act
        var result = await InsuranceFunctions.Create(CreateContext(), ValidRequest, _repository);

        // Assert
        Assert.IsType<Created<InsurancePolicy>>(result);
        await _repository.Received(1).CreateAsync(_userId,
            Arg.Is<InsurancePolicyEntity>(p => p.Name == "Golf" && p.ValidUntil == new DateOnly(2027, 5, 1)));
    }

    [Fact]
    public async Task CreateAndUpdate_WithInvalidRequest_ReturnBadRequest()
    {
        Assert.Equal(400, GetStatusCode(await InsuranceFunctions.Create(CreateContext(), InvalidRequest, _repository)));
        Assert.Equal(400, GetStatusCode(
            await InsuranceFunctions.Update(CreateContext(), _policyId, InvalidRequest, _repository)));
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 404)]
    public async Task Update_MapsOwnership(bool owned, int expectedStatus)
    {
        // Arrange
        _repository.UpdateAsync(_userId, _policyId, Arg.Any<InsurancePolicyEntity>())
            .Returns(owned ? CreateTestPolicy() : null);

        // Act
        var result = await InsuranceFunctions.Update(CreateContext(), _policyId, ValidRequest, _repository);

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
    }

    [Fact]
    public async Task Delete_WhenNotOwned_ReturnsNotFoundAndTouchesNoFiles()
    {
        // Arrange
        _repository.GetDocumentIdsAsync(_userId, _policyId).Returns((IReadOnlyList<Guid>?)null);

        // Act
        var result = await Delete();

        // Assert
        Assert.Equal(404, GetStatusCode(result));
        Assert.Empty(_storage.ReceivedCalls());
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
    }

    [Fact]
    public async Task Delete_RemovesFilesBeforeRows()
    {
        // Arrange
        Guid[] documentIds = [Guid.NewGuid(), Guid.NewGuid()];
        _repository.GetDocumentIdsAsync(_userId, _policyId).Returns(documentIds);
        _storage.DeleteAsync(_userId, documentIds).Returns(Result<bool>.Success(true));
        _repository.DeleteAsync(_userId, _policyId).Returns(true);

        // Act
        var result = await Delete();

        // Assert
        Assert.Equal(204, GetStatusCode(result));
        Received.InOrder(() =>
        {
            _storage.DeleteAsync(_userId, documentIds);
            _repository.DeleteAsync(_userId, _policyId);
        });
    }

    [Fact]
    public async Task Delete_WhenStorageFails_KeepsPolicy()
    {
        // Arrange
        _repository.GetDocumentIdsAsync(_userId, _policyId).Returns([Guid.NewGuid()]);
        _storage.DeleteAsync(_userId, Arg.Any<IReadOnlyList<Guid>>()).Returns(Result<bool>.Failure("boom"));

        // Act
        var result = await Delete();

        // Assert
        Assert.Equal(502, GetStatusCode(result));
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
    }

    [Fact]
    public async Task Delete_WithoutDocuments_DoesNotNeedStorage()
    {
        // Arrange
        _repository.GetDocumentIdsAsync(_userId, _policyId).Returns(Array.Empty<Guid>());
        _repository.DeleteAsync(_userId, _policyId).Returns(true);

        // Act
        var result = await Delete();

        // Assert
        Assert.Equal(204, GetStatusCode(result));
        Assert.Empty(_storage.ReceivedCalls());
    }
}
