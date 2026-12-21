using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Domain;

/// <summary>
/// Writes to the caller's own items only; they are read, and given a priority by either partner,
/// through <see cref="IFamilyRepository"/>.
/// </summary>
public interface IFamilyRecurringItemRepository
{
    Task<FamilyRecurringExpense> CreateAsync(Guid userId, FamilyRecurringItemEntity item);
    Task<FamilyRecurringExpense?> UpdateAsync(Guid userId, Guid id, FamilyRecurringItemEntity item);
    Task<bool> DeleteAsync(Guid userId, Guid id);
}
