using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Domain;

public enum JoinFamilyResult
{
    Joined,
    InvalidCode,
    OwnCode,
    AlreadyInSharedFamily,
}

public interface IFamilyRepository
{
    /// <summary>The caller's family, or just the caller when they are not in one.</summary>
    Task<FamilyOverview> GetOverviewAsync(Guid userId);

    /// <summary>
    /// Replaces the family's outstanding invite, creating the family when there is none. Null when the caller
    /// already shares a family: it is for two people, so nobody can let a third in without the other agreeing.
    /// </summary>
    Task<FamilyInvite?> CreateInviteAsync(Guid userId, string code);

    /// <summary>Consumes the invite and moves the caller into its family. Nothing changes unless Joined.</summary>
    Task<JoinFamilyResult> JoinAsync(Guid userId, string code);

    /// <summary>False when the caller is not in a family.</summary>
    Task<bool> LeaveAsync(Guid userId);

    /// <summary>
    /// Covers recurring expenses and custom items. False unless the item belongs to the caller, or to a member
    /// of the caller's family who has not hidden it.
    /// </summary>
    Task<bool> UpdatePriorityAsync(Guid userId, Guid itemId, string priority);

    /// <summary>
    /// A document of the caller's or of a member of the caller's family, once its file has arrived. Null otherwise.
    /// </summary>
    Task<StoredDocument?> GetInsuranceDocumentAsync(Guid userId, Guid documentId);
}
