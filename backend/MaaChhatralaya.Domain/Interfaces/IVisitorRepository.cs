using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IVisitorRepository
{
    Task AddAsync(
        Visitor visitor);

    Task<Visitor?> GetByIdAsync(
        long visitorId,
        long tenantId);

    Task<List<Visitor>> GetByStudentIdAsync(
        long studentId,
        long tenantId);

    Task UpdateAsync(
        Visitor visitor);

    Task SaveChangesAsync();
}