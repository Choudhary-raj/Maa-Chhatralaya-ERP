using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IHostelRepository
{
    Task AddAsync(Hostel hostel);

    Task<bool> NameExistsAsync(
        long tenantId,
        string normalizedName,
        long? excludingHostelId = null);

    Task<bool> HostelCodeExistsAsync(
        long tenantId,
        string hostelCode,
        long? excludingHostelId = null);

    Task<List<Hostel>> GetAllAsync(long tenantId);

    Task<Hostel?> GetByIdAsync(long hostelId, long tenantId);

    Task<Hostel?> GetByIdForUpdateAsync(long hostelId, long tenantId);

    Task<bool> UpdateAsync(Hostel hostel, long tenantId);

    Task<bool> DeactivateAsync(long hostelId, long tenantId);

    Task<bool> ReactivateAsync(long hostelId, long tenantId);
}