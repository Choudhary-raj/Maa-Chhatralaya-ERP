using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IHostelService
{
    Task CreateAsync(Hostel hostel);

    Task<bool> ProvisionMissingMainBranchAsync(long hostelId);

    Task<List<Hostel>> GetAllAsync();

    Task<Hostel?> GetByIdAsync(long hostelId);

    Task UpdateAsync(Hostel hostel, string? timeZone = null);

    Task DeactivateAsync(Hostel hostel);

    Task ReactivateAsync(long hostelId);
}