using System.Security.Cryptography;

namespace HowAreMyFinances.Api.Domain;

public static class FamilyInviteCode
{
    public const int Length = 10;

    // Without I, L, O, 0 and 1, which are easily mixed up when a code is read out or retyped.
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, Length);

    public static string Normalise(string code) => code.Trim().ToUpperInvariant();
}
