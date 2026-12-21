using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Middleware;
using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Functions;

public static class SavingsFunctions
{
    public static async Task<IResult> Create(
        HttpContext context,
        SaveSavingsEntryRequest request,
        ISavingsRepository savingsRepository)
    {
        var validation = SavingsEntryEntity.Create(request.Kind, request.Institution, request.Amount, request.Note);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var userId = context.GetUserId();
        var entry = await savingsRepository.CreateAsync(userId, validation.Value!);
        return Results.Created($"/v1/savings/{entry.Id}", entry);
    }

    public static async Task<IResult> Update(
        HttpContext context,
        Guid id,
        SaveSavingsEntryRequest request,
        ISavingsRepository savingsRepository)
    {
        var validation = SavingsEntryEntity.Create(request.Kind, request.Institution, request.Amount, request.Note);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var userId = context.GetUserId();
        var entry = await savingsRepository.UpdateAsync(userId, id, validation.Value!);

        return entry is null
            ? Results.NotFound(new { error = "Savings entry not found" })
            : Results.Ok(entry);
    }

    public static async Task<IResult> Delete(HttpContext context, Guid id, ISavingsRepository savingsRepository)
    {
        var userId = context.GetUserId();
        var deleted = await savingsRepository.DeleteAsync(userId, id);

        return deleted
            ? Results.NoContent()
            : Results.NotFound(new { error = "Savings entry not found" });
    }
}
