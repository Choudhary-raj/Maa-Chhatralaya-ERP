using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IComplaintRepository
{
    Task AddAsync(
        Complaint complaint);

    Task<Complaint?> GetByIdAsync(
        long complaintId,
        long tenantId);

    Task<List<Complaint>>
        GetAllAsync(
            long tenantId);

    Task<List<Complaint>>
        GetByStudentIdAsync(
            long studentId,
            long tenantId);

    Task UpdateAsync(
        Complaint complaint);

    Task SaveChangesAsync();
}