namespace MaaChhatralaya.Application.Contracts;

public interface IAssignmentOwnershipService
{
    Task CreateAsync(long assignmentId, long branchId, DateTime createdAt);
}
