using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IStaffService
{
    Task CreateAsync(Staff staff);

    Task<List<Staff>> GetAllAsync();
}
