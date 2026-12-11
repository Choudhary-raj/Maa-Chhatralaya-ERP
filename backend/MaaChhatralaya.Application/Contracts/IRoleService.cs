using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IRoleService
{
    Task<IEnumerable<SystemRole>> GetAllAsync();

    Task<SystemRole?> GetByIdAsync(
        long roleId);
}