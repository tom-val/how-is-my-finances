using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Domain;

public enum AddDocumentOutcome
{
    Added,
    PolicyNotFound,
    LimitReached,
}

/// <summary>
/// The caller's own policies and documents only; what the family sees is read through
/// <see cref="IFamilyRepository"/>. Stored files are not touched here: delete them before their rows.
/// </summary>
public interface IInsuranceRepository
{
    Task<InsurancePolicy> CreateAsync(Guid userId, InsurancePolicyEntity policy);
    Task<InsurancePolicy?> UpdateAsync(Guid userId, Guid id, InsurancePolicyEntity policy);
    Task<bool> DeleteAsync(Guid userId, Guid id);

    /// <summary>All documents of the policy, uploaded or not. Null when the policy is not the caller's.</summary>
    Task<IReadOnlyList<Guid>?> GetDocumentIdsAsync(Guid userId, Guid policyId);

    /// <summary>Reserves a document whose file is still to come. The id is meaningful only when Added.</summary>
    Task<(AddDocumentOutcome Outcome, Guid Id)> AddDocumentAsync(
        Guid userId, Guid policyId, InsuranceDocumentEntity document);

    Task<bool> OwnsDocumentAsync(Guid userId, Guid documentId);

    /// <summary>Marks the file as arrived, so that the document is listed. Null when it is not the caller's.</summary>
    Task<InsuranceDocument?> CompleteDocumentAsync(Guid userId, Guid documentId, long sizeBytes);

    /// <summary>Documents whose file never arrived, once their upload URL can no longer be used.</summary>
    Task<IReadOnlyList<Guid>> GetAbandonedDocumentIdsAsync(Guid userId);

    /// <summary>The number of rows deleted.</summary>
    Task<int> DeleteDocumentsAsync(Guid userId, IReadOnlyList<Guid> documentIds);
}
