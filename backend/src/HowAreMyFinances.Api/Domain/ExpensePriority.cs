namespace HowAreMyFinances.Api.Domain;

/// <summary>How necessary a recurring expense is; null in the database means not classified yet.</summary>
public static class ExpensePriority
{
    public const string Essential = "essential";
    public const string NiceToHave = "nice_to_have";
    public const string Savings = "savings";

    public const string InvalidError = "Priority must be essential, nice_to_have or savings";

    public static bool IsValid(string? priority) => priority is Essential or NiceToHave or Savings;
}
