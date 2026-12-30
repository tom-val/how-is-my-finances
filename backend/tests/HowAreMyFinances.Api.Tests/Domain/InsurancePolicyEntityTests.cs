using HowAreMyFinances.Api.Domain;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Domain;

public class InsurancePolicyEntityTests
{
    private static Result<InsurancePolicyEntity> Create(
        string? kind = "car", string? name = "Golf", string? insurer = "ERGO", string? policyNumber = null,
        DateOnly? validUntil = null, decimal? yearlyCost = null, string? note = null) =>
        InsurancePolicyEntity.Create(kind, name, insurer, policyNumber, validUntil, yearlyCost, note);

    [Theory]
    [InlineData("car")]
    [InlineData("home")]
    [InlineData("travel")]
    [InlineData("health")]
    [InlineData("life")]
    [InlineData("other")]
    public void Create_WithKnownKind_ReturnsSuccess(string kind)
    {
        Assert.Equal(kind, Create(kind: kind).Value!.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("boat")]
    public void Create_WithUnknownKind_ReturnsFailure(string? kind)
    {
        Assert.Contains("Kind", Create(kind: kind).Error!);
    }

    [Fact]
    public void Create_TrimsAndStoresBlankOptionalsAsNull()
    {
        // Act
        var policy = Create(name: " Golf ", insurer: " ERGO ", policyNumber: " ", note: "  ").Value!;

        // Assert
        Assert.Equal("Golf", policy.Name);
        Assert.Equal("ERGO", policy.Insurer);
        Assert.Null(policy.PolicyNumber);
        Assert.Null(policy.Note);
        Assert.Null(policy.ValidUntil);
        Assert.Null(policy.YearlyCost);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Create_WithoutNameOrInsurer_ReturnsFailure(string? value)
    {
        Assert.Contains("Name", Create(name: value).Error!);
        Assert.Contains("Insurer", Create(insurer: value).Error!);
    }

    [Fact]
    public void Create_AcceptsTextsUpToTheLimits()
    {
        Assert.True(Create(name: new string('a', 100), insurer: new string('a', 100),
            policyNumber: new string('1', 50), note: new string('a', 500)).IsSuccess);
        Assert.Contains("Name", Create(name: new string('a', 101)).Error!);
        Assert.Contains("Insurer", Create(insurer: new string('a', 101)).Error!);
        Assert.Contains("Policy number", Create(policyNumber: new string('1', 51)).Error!);
        Assert.Contains("Note", Create(note: new string('a', 501)).Error!);
    }

    [Fact]
    public void Create_ChecksCostRange()
    {
        Assert.Equal(0m, Create(yearlyCost: 0m).Value!.YearlyCost);
        Assert.Contains("cost", Create(yearlyCost: -0.01m).Error!);
        Assert.Contains("cost", Create(yearlyCost: 10_000_000_000m).Error!);
    }

    [Fact]
    public void Create_AcceptsPolicyThatHasRunOut()
    {
        Assert.Equal(new DateOnly(2020, 1, 1), Create(validUntil: new DateOnly(2020, 1, 1)).Value!.ValidUntil);
    }
}
