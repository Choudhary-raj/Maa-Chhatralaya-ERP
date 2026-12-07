using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IComplaintService
{
    Task CreateAsync(
        Complaint complaint);

    Task<Complaint?> GetByIdAsync(
        long complaintId);

    Task<List<Complaint>>
        GetAllAsync();

    Task<List<Complaint>>
        GetByStudentIdAsync(
            long studentId);

    Task ResolveAsync(
        long complaintId);
}