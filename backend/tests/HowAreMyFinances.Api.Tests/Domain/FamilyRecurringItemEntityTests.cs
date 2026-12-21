using HowAreMyFinances.Api.Domain;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Domain;

public class FamilyRecurringItemEntityTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("essential")]
    public void Create_WithValidInput_TrimsAndRounds(string? priority)
    {
        var result = FamilyRecurringItemEntity.Create("  Nanny ", 120.005m, priority);

        Assert.True(result.IsSuccess);
        Assert.Equal("Nanny", result.Value!.ItemName);
        Assert.Equal(120.01m, result.Value.Amount);
        Assert.Equal(priority, result.Value.Priority);
    }

    [Theory]
    [InlineData(null, 10, null)]
    [InlineData("  ", 10, null)]
    [InlineData("Nanny", 0, null)]
    [InlineData("Nanny", -5, null)]
    [InlineData("Nanny", 0.004, null)]
    [InlineData("Nanny", 10_000_000_000, null)]
    [InlineData("Nanny", 10, "urgent")]
    public void Create_WithInvalidInput_ReturnsFailure(string? name, double amount, string? priority)
    {
        Assert.False(FamilyRecurringItemEntity.Create(name, (decimal)amount, priority).IsSuccess);
    }

    [Fact]
    public void Create_WithTooLongName_ReturnsFailure()
    {
        Assert.False(FamilyRecurringItemEntity.Create(new string('a', 101), 10m, null).IsSuccess);
    }
}
