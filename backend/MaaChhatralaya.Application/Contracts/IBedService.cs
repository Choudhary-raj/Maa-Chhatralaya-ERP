using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IBedService
{
    Task CreateAsync(Bed bed);

    Task<Bed?> GetByIdAsync(
        long bedId);

    Task<List<Bed>> GetByRoomAsync(
        long roomId);

    Task<List<Bed>> GetAllAsync();

    Task UpdateAsync(Bed bed);

    Task DeactivateAsync(Bed bed);
    
}