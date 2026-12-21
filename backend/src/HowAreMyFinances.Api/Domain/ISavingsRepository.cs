using HowAreMyFinances.Api.Models;

namespace HowAreMyFinances.Api.Domain;

/// <summary>Writes only; entries are read as part of the family overview.</summary>
public interface ISavingsRepository
{
    Task<SavingsEntry> CreateAsync(Guid userId, SavingsEntryEntity entry);
    Task<SavingsEntry?> UpdateAsync(Guid userId, Guid id, SavingsEntryEntity entry);
    Task<bool> DeleteAsync(Guid userId, Guid id);
}
