using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IAssignmentOwnershipRepository
{
    Task AddAsync(AssignmentOwnership ownership);
    Task SaveChangesAsync();
}
