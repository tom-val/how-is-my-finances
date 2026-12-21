using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Functions;
using HowAreMyFinances.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Functions;

public class FamilyRecurringItemFunctionsTests
{
    private static readonly SaveFamilyRecurringItemRequest ValidRequest = new(" Nanny ", 120m, "essential");
    private static readonly SaveFamilyRecurringItemRequest InvalidRequest = new("Nanny", 0m, null);

    private readonly IFamilyRecurringItemRepository _repository = Substitute.For<IFamilyRecurringItemRepository>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _id = Guid.NewGuid();

    private HttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Items["UserId"] = _userId;
        return context;
    }

    private FamilyRecurringExpense Item() => new(_id, _userId, "Nanny", 120m, null, null, "essential", true);

    private static int StatusCode(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

    [Fact]
    public async Task Create_WithValidRequest_StoresTrimmedItemForCaller()
    {
        _repository.CreateAsync(_userId, Arg.Any<FamilyRecurringItemEntity>()).Returns(Item());

        var result = await FamilyRecurringItemFunctions.Create(CreateContext(), ValidRequest, _repository);

        Assert.Equal(_id, Assert.IsType<Created<FamilyRecurringExpense>>(result).Value!.Id);
        await _repository.Received(1).CreateAsync(_userId,
            Arg.Is<FamilyRecurringItemEntity>(i => i.ItemName == "Nanny" && i.Priority == "essential"));
    }

    [Fact]
    public async Task CreateAndUpdate_WithInvalidRequest_ReturnBadRequest()
    {
        Assert.Equal(400, StatusCode(
            await FamilyRecurringItemFunctions.Create(CreateContext(), InvalidRequest, _repository)));
        Assert.Equal(400, StatusCode(
            await FamilyRecurringItemFunctions.Update(CreateContext(), _id, InvalidRequest, _repository)));
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 404)]
    public async Task Update_MapsResult(bool owned, int expectedStatus)
    {
        _repository.UpdateAsync(_userId, _id, Arg.Any<FamilyRecurringItemEntity>()).Returns(owned ? Item() : null);

        Assert.Equal(expectedStatus, StatusCode(
            await FamilyRecurringItemFunctions.Update(CreateContext(), _id, ValidRequest, _repository)));
    }

    [Theory]
    [InlineData(true, 204)]
    [InlineData(false, 404)]
    public async Task Delete_MapsResult(bool deleted, int expectedStatus)
    {
        _repository.DeleteAsync(_userId, _id).Returns(deleted);

        Assert.Equal(expectedStatus, StatusCode(
            await FamilyRecurringItemFunctions.Delete(CreateContext(), _id, _repository)));
    }
}
