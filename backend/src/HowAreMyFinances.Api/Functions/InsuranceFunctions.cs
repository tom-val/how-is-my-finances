using HowAreMyFinances.Api.Domain;
using HowAreMyFinances.Api.Middleware;
using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Functions;

public static class InsuranceFunctions
{
    public static async Task<IResult> Create(
        HttpContext context,
        SaveInsurancePolicyRequest request,
        IInsuranceRepository insuranceRepository)
    {
        var validation = Validate(request);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var policy = await insuranceRepository.CreateAsync(context.GetUserId(), validation.Value!);
        return Results.Created($"/v1/insurance/{policy.Id}", policy);
    }

    public static async Task<IResult> Update(
        HttpContext context,
        Guid id,
        SaveInsurancePolicyRequest request,
        IInsuranceRepository insuranceRepository)
    {
        var validation = Validate(request);
        if (!validation.IsSuccess)
            return Results.BadRequest(new { error = validation.Error });

        var policy = await insuranceRepository.UpdateAsync(context.GetUserId(), id, validation.Value!);
        return policy is null ? PolicyNotFound() : Results.Ok(policy);
    }

    /// <summary>Files first: once the rows are gone, nothing says which files belonged to the policy.</summary>
    public static async Task<IResult> Delete(
        HttpContext context,
        Guid id,
        IInsuranceRepository insuranceRepository,
        IDocumentStorage documentStorage)
    {
        var userId = context.GetUserId();
        var documentIds = await insuranceRepository.GetDocumentIdsAsync(userId, id);
        if (documentIds is null)
            return PolicyNotFound();

        if (documentIds.Count > 0)
        {
            var filesDeleted = await documentStorage.DeleteAsync(userId, documentIds);
            if (!filesDeleted.IsSuccess)
                return InsuranceDocumentFunctions.StorageFailed();
        }

        return await insuranceRepository.DeleteAsync(userId, id) ? Results.NoContent() : PolicyNotFound();
    }

    internal static IResult PolicyNotFound() => Results.NotFound(new { error = "Insurance policy not found" });

    private static Result<InsurancePolicyEntity> Validate(SaveInsurancePolicyRequest request) =>
        InsurancePolicyEntity.Create(request.Kind, request.Name, request.Insurer, request.PolicyNumber,
            request.ValidUntil, request.YearlyCost, request.Note);
}
