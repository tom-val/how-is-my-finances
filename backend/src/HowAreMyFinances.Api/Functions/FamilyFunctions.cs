using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Middleware;
using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Functions;

public static class FamilyFunctions
{
    public static async Task<IResult> Get(HttpContext context, IFamilyRepository familyRepository)
    {
        var userId = context.GetUserId();
        var overview = await familyRepository.GetOverviewAsync(userId);
        return Results.Ok(overview);
    }

    public static async Task<IResult> CreateInvite(HttpContext context, IFamilyRepository familyRepository)
    {
        var userId = context.GetUserId();
        var invite = await familyRepository.CreateInviteAsync(userId, FamilyInviteCode.Generate());

        return invite is null
            ? Results.Conflict(new { error = "You already share a family with someone" })
            : Results.Ok(invite);
    }

    public static async Task<IResult> Join(
        HttpContext context,
        JoinFamilyRequest request,
        IFamilyRepository familyRepository)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Results.BadRequest(new { error = "Code is required" });

        var userId = context.GetUserId();
        var result = await familyRepository.JoinAsync(userId, FamilyInviteCode.Normalise(request.Code));

        return result switch
        {
            JoinFamilyResult.Joined => Results.NoContent(),
            JoinFamilyResult.InvalidCode => Results.NotFound(new { error = "The code is not valid or has expired" }),
            JoinFamilyResult.OwnCode => Results.Conflict(new { error = "This is your own family's code" }),
            JoinFamilyResult.AlreadyInSharedFamily => Results.Conflict(new { error = "You already share a family with someone" }),
            _ => throw new InvalidOperationException($"Unexpected join result: {result}"),
        };
    }

    public static async Task<IResult> Leave(HttpContext context, IFamilyRepository familyRepository)
    {
        var userId = context.GetUserId();
        var left = await familyRepository.LeaveAsync(userId);

        return left
            ? Results.NoContent()
            : Results.NotFound(new { error = "You are not in a family" });
    }

    public static async Task<IResult> UpdatePriority(
        HttpContext context,
        Guid id,
        UpdatePriorityRequest request,
        IFamilyRepository familyRepository)
    {
        if (!ExpensePriority.IsValid(request.Priority))
            return Results.BadRequest(new { error = ExpensePriority.InvalidError });

        var userId = context.GetUserId();
        var updated = await familyRepository.UpdatePriorityAsync(userId, id, request.Priority!);

        return updated
            ? Results.NoContent()
            : Results.NotFound(new { error = "Recurring expense not found" });
    }
}
