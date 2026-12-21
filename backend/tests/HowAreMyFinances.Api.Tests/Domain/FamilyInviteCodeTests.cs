using HowAreMyFinances.Api.Domain;
using Xunit;

namespace HowAreMyFinances.Api.Tests.Domain;

public class FamilyInviteCodeTests
{
    [Fact]
    public void Generate_ReturnsTenCharactersWithoutLookAlikes()
    {
        for (var i = 0; i < 200; i++)
        {
            var code = FamilyInviteCode.Generate();

            Assert.Equal(10, code.Length);
            Assert.All(code, c => Assert.Contains(c, FamilyInviteCode.Alphabet));
            Assert.DoesNotContain(code, c => "ILO01".Contains(c));
        }
    }

    [Fact]
    public void Generate_ReturnsDifferentCodes()
    {
        var codes = Enumerable.Range(0, 200).Select(_ => FamilyInviteCode.Generate()).ToHashSet();

        Assert.Equal(200, codes.Count);
    }

    [Fact]
    public void Normalise_TrimsAndUpperCases()
    {
        Assert.Equal("ABCDEFGH23", FamilyInviteCode.Normalise("  abcdEFgh23\n"));
    }
}
