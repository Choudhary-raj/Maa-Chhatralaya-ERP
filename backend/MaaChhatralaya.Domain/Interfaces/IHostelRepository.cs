using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IHostelRepository
{
    Task AddAsync(Hostel hostel);

    Task<List<Hostel>> GetAllAsync();

    Task<Hostel?> GetByIdAsync(long hostelId);

    Task UpdateAsync(Hostel hostel);

    Task DeactivateAsync(Hostel hostel);
}