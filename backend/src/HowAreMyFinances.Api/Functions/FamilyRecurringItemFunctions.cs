using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Middleware;
using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Functions;

public static class FamilyRecurringItemFunctions
{
    private const string NotFoundError = "Family recurring item not found";

    public static async Task<IResult> Create(
        HttpContext context,
        SaveFamilyRecurringItemRequest request,
        IFamilyRecurringItemRepository repository)
    {
        var validation = FamilyRecurringItemEntity.Create(request.ItemName, request.Amount, request.Priority);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var item = await repository.CreateAsync(context.GetUserId(), validation.Value!);
        return Results.Created($"/v1/family/recurring-items/{item.Id}", item);
    }

    public static async Task<IResult> Update(
        HttpContext context,
        Guid id,
        SaveFamilyRecurringItemRequest request,
        IFamilyRecurringItemRepository repository)
    {
        var validation = FamilyRecurringItemEntity.Create(request.ItemName, request.Amount, request.Priority);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var item = await repository.UpdateAsync(context.GetUserId(), id, validation.Value!);
        return item is null
            ? Results.NotFound(new { error = NotFoundError })
            : Results.Ok(item);
    }

    public static async Task<IResult> Delete(HttpContext context, Guid id, IFamilyRecurringItemRepository repository)
    {
        return await repository.DeleteAsync(context.GetUserId(), id)
            ? Results.NoContent()
            : Results.NotFound(new { error = NotFoundError });
    }
}
