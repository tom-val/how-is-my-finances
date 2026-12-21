using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Functions;
using HowAreMyFinances.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Functions;

public class SavingsFunctionsTests
{
    private readonly ISavingsRepository _savingsRepository = Substitute.For<ISavingsRepository>();
    private readonly Guid _userId = Guid.NewGuid();

    private static readonly SaveSavingsEntryRequest ValidRequest = new("bank_account", " Swedbank ", null, " ");
    private static readonly SaveSavingsEntryRequest InvalidRequest = new("bank_account", "", null, null);

    private HttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Items["UserId"] = _userId;
        return context;
    }

    private static int GetStatusCode(IResult result)
    {
        var statusCodeResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        return statusCodeResult.StatusCode!.Value;
    }

    private SavingsEntry CreateTestEntry(Guid? id = null) =>
        new(id ?? Guid.NewGuid(), _userId, "bank_account", "Swedbank", null, null, DateTime.UtcNow);

    [Fact]
    public async Task Create_WithValidRequest_StoresTrimmedEntry()
    {
        // Arrange
        var entry = CreateTestEntry();
        _savingsRepository.CreateAsync(_userId, Arg.Any<SavingsEntryEntity>()).Returns(entry);

        // Act
        var result = await SavingsFunctions.Create(CreateContext(), ValidRequest, _savingsRepository);

        // Assert
        Assert.Equal(entry.Id, Assert.IsType<Created<SavingsEntry>>(result).Value!.Id);
        await _savingsRepository.Received(1).CreateAsync(_userId,
            Arg.Is<SavingsEntryEntity>(e => e.Institution == "Swedbank" && e.Note == null));
    }

    [Fact]
    public async Task Create_WithInvalidRequest_ReturnsBadRequest()
    {
        // Act
        var result = await SavingsFunctions.Create(CreateContext(), InvalidRequest, _savingsRepository);

        // Assert
        Assert.Equal(400, GetStatusCode(result));
        await _savingsRepository.DidNotReceive().CreateAsync(Arg.Any<Guid>(), Arg.Any<SavingsEntryEntity>());
    }

    [Fact]
    public async Task Update_WhenOwned_ReturnsUpdated()
    {
        // Arrange
        var id = Guid.NewGuid();
        _savingsRepository.UpdateAsync(_userId, id, Arg.Any<SavingsEntryEntity>()).Returns(CreateTestEntry(id));

        // Act
        var result = await SavingsFunctions.Update(CreateContext(), id, ValidRequest, _savingsRepository);

        // Assert
        Assert.Equal(id, Assert.IsType<Ok<SavingsEntry>>(result).Value!.Id);
    }

    [Fact]
    public async Task Update_WhenNotOwned_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _savingsRepository.UpdateAsync(_userId, id, Arg.Any<SavingsEntryEntity>()).Returns((SavingsEntry?)null);

        // Act
        var result = await SavingsFunctions.Update(CreateContext(), id, ValidRequest, _savingsRepository);

        // Assert
        Assert.Equal(404, GetStatusCode(result));
    }

    [Fact]
    public async Task Update_WithInvalidRequest_ReturnsBadRequest()
    {
        // Act
        var result = await SavingsFunctions.Update(CreateContext(), Guid.NewGuid(), InvalidRequest, _savingsRepository);

        // Assert
        Assert.Equal(400, GetStatusCode(result));
        await _savingsRepository.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<SavingsEntryEntity>());
    }

    [Theory]
    [InlineData(true, 204)]
    [InlineData(false, 404)]
    public async Task Delete_MapsResult(bool deleted, int expectedStatus)
    {
        // Arrange
        var id = Guid.NewGuid();
        _savingsRepository.DeleteAsync(_userId, id).Returns(deleted);

        // Act
        var result = await SavingsFunctions.Delete(CreateContext(), id, _savingsRepository);

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
    }
}
