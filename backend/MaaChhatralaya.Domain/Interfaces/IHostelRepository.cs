using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IHostelRepository
{
    Task AddAsync(Hostel hostel);

    Task<List<Hostel>> GetAllAsync(long tenantId);

    Task<Hostel?> GetByIdAsync(long hostelId, long tenantId);

    Task<bool> UpdateAsync(Hostel hostel, long tenantId);

    Task<bool> DeactivateAsync(long hostelId, long tenantId);
}