using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IRoleRepository
{
    Task<IEnumerable<SystemRole>> GetAllAsync();

    Task<SystemRole?> GetByIdAsync(
        long roleId);
}