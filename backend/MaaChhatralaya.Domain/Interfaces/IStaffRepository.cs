using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IStaffRepository
{
    Task AddAsync(Staff staff);

    Task<List<Staff>> GetAllAsync(long tenantId, long? branchId, bool? isActive);

    Task<Staff?> GetByIdAsync(long staffId, long tenantId);

    Task<bool> UpdateAsync(long staffId, long tenantId, string fullName, long? branchId);

    Task<bool> DeactivateAsync(long staffId, long tenantId);
}
