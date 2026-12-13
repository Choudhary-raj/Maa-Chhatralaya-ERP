using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IStaffRepository
{
    Task AddAsync(Staff staff);

    Task<List<Staff>> GetAllAsync(long tenantId);
}
