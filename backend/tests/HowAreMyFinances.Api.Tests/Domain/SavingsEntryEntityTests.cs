using HowAreMyFinances.Api.Domain;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Domain;

public class SavingsEntryEntityTests
{
    [Theory]
    [InlineData("bank_account")]
    [InlineData("deposit")]
    [InlineData("child_fund")]
    [InlineData("pension_second_pillar")]
    [InlineData("pension_third_pillar")]
    [InlineData("investment")]
    [InlineData("cash")]
    [InlineData("other")]
    public void Create_WithKnownKind_ReturnsSuccess(string kind)
    {
        // Act
        var result = SavingsEntryEntity.Create(kind, "Swedbank", 100m, "Holiday fund");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(kind, result.Value!.Kind);
        Assert.Equal(100m, result.Value.Amount);
        Assert.Equal("Holiday fund", result.Value.Note);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("crypto")]
    public void Create_WithUnknownKind_ReturnsFailure(string? kind)
    {
        // Act
        var result = SavingsEntryEntity.Create(kind, "Swedbank", 100m, null);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Kind", result.Error!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutInstitution_ReturnsFailure(string? institution)
    {
        // Act
        var result = SavingsEntryEntity.Create("cash", institution, null, null);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Institution", result.Error!);
    }

    [Fact]
    public void Create_TrimsBeforeCheckingLengths()
    {
        // Act
        var result = SavingsEntryEntity.Create(
            "cash", $"  {new string('a', 100)}  ", null, $"  {new string('b', 500)}  ");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(100, result.Value!.Institution.Length);
        Assert.Equal(500, result.Value.Note!.Length);
    }

    [Fact]
    public void Create_WithTooLongInstitution_ReturnsFailure()
    {
        Assert.Contains("Institution", SavingsEntryEntity.Create("cash", new string('a', 101), null, null).Error!);
    }

    [Fact]
    public void Create_WithTooLongNote_ReturnsFailure()
    {
        Assert.Contains("Note", SavingsEntryEntity.Create("cash", "Home", null, new string('a', 501)).Error!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Create_WithBlankNote_StoresNull(string? note)
    {
        Assert.Null(SavingsEntryEntity.Create("cash", "Home", null, note).Value!.Note);
    }

    [Fact]
    public void Create_AmountMayBeMissingOrZero()
    {
        Assert.Null(SavingsEntryEntity.Create("cash", "Home", null, null).Value!.Amount);
        Assert.Equal(0m, SavingsEntryEntity.Create("cash", "Home", 0m, null).Value!.Amount);
    }

    [Fact]
    public void Create_WithAmountOutOfRange_ReturnsFailure()
    {
        Assert.Contains("Amount", SavingsEntryEntity.Create("cash", "Home", -0.01m, null).Error!);
        Assert.Contains("Amount", SavingsEntryEntity.Create("cash", "Home", 10_000_000_000m, null).Error!);
    }
}
