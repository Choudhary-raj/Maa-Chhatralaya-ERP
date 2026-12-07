using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(
        IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<IEnumerable<SystemRole>>
        GetAllAsync()
    {
        return await _roleRepository
            .GetAllAsync();
    }

    public async Task<SystemRole?>
        GetByIdAsync(
            long roleId)
    {
        return await _roleRepository
            .GetByIdAsync(roleId);
    }
}