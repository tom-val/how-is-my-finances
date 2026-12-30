using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Functions;
using HowAreMyFinances.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Functions;

public class FamilyFunctionsTests
{
    private readonly IFamilyRepository _familyRepository = Substitute.For<IFamilyRepository>();
    private readonly Guid _userId = Guid.NewGuid();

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

    [Fact]
    public async Task Get_ReturnsOverviewOfCaller()
    {
        // Arrange
        var overview = new FamilyOverview([new FamilyMember(_userId, null, true)], [], [], [], []);
        _familyRepository.GetOverviewAsync(_userId).Returns(overview);

        // Act
        var result = await FamilyFunctions.Get(CreateContext(), _familyRepository);

        // Assert
        Assert.Same(overview, Assert.IsType<Ok<FamilyOverview>>(result).Value);
    }

    [Fact]
    public async Task CreateInvite_StoresGeneratedCodeForCaller()
    {
        // Arrange
        _familyRepository.CreateInviteAsync(_userId, Arg.Any<string>())
            .Returns(call => new FamilyInvite(call.Arg<string>(), DateTime.UtcNow.AddDays(7)));

        // Act
        var result = await FamilyFunctions.CreateInvite(CreateContext(), _familyRepository);

        // Assert
        var invite = Assert.IsType<Ok<FamilyInvite>>(result).Value!;
        Assert.Equal(FamilyInviteCode.Length, invite.Code.Length);
    }

    [Fact]
    public async Task CreateInvite_WhenAlreadySharingFamily_ReturnsConflict()
    {
        _familyRepository.CreateInviteAsync(_userId, Arg.Any<string>()).Returns((FamilyInvite?)null);

        var result = await FamilyFunctions.CreateInvite(CreateContext(), _familyRepository);

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Theory]
    [InlineData(JoinFamilyResult.Joined, 204)]
    [InlineData(JoinFamilyResult.InvalidCode, 404)]
    [InlineData(JoinFamilyResult.OwnCode, 409)]
    [InlineData(JoinFamilyResult.AlreadyInSharedFamily, 409)]
    public async Task Join_NormalisesCodeAndMapsResult(JoinFamilyResult joinResult, int expectedStatus)
    {
        // Arrange
        _familyRepository.JoinAsync(_userId, "ABCDEFGH23").Returns(joinResult);

        // Act
        var result = await FamilyFunctions.Join(CreateContext(), new JoinFamilyRequest(" abcdefgh23 "), _familyRepository);

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
        await _familyRepository.Received(1).JoinAsync(_userId, "ABCDEFGH23");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Join_WithoutCode_ReturnsBadRequest(string? code)
    {
        // Act
        var result = await FamilyFunctions.Join(CreateContext(), new JoinFamilyRequest(code), _familyRepository);

        // Assert
        Assert.Equal(400, GetStatusCode(result));
        await _familyRepository.DidNotReceive().JoinAsync(Arg.Any<Guid>(), Arg.Any<string>());
    }

    [Theory]
    [InlineData(true, 204)]
    [InlineData(false, 404)]
    public async Task Leave_MapsResult(bool left, int expectedStatus)
    {
        // Arrange
        _familyRepository.LeaveAsync(_userId).Returns(left);

        // Act
        var result = await FamilyFunctions.Leave(CreateContext(), _familyRepository);

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
    }

    [Theory]
    [InlineData(true, 204)]
    [InlineData(false, 404)]
    public async Task UpdatePriority_MapsResult(bool updated, int expectedStatus)
    {
        // Arrange
        var id = Guid.NewGuid();
        _familyRepository.UpdatePriorityAsync(_userId, id, "essential").Returns(updated);

        // Act
        var result = await FamilyFunctions.UpdatePriority(
            CreateContext(), id, new UpdatePriorityRequest("essential"), _familyRepository);

        // Assert
        Assert.Equal(expectedStatus, GetStatusCode(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("urgent")]
    public async Task UpdatePriority_WithInvalidValue_ReturnsBadRequest(string? priority)
    {
        // Act
        var result = await FamilyFunctions.UpdatePriority(
            CreateContext(), Guid.NewGuid(), new UpdatePriorityRequest(priority), _familyRepository);

        // Assert
        Assert.Equal(400, GetStatusCode(result));
        await _familyRepository.DidNotReceive().UpdatePriorityAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>());
    }
}
