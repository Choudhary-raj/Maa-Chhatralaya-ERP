using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IStudentRepository
{
    Task AddAsync(Student student);

    Task<Student?> GetByIdAsync(
        long studentId,
        long tenantId);

    Task<Student?> GetByCodeAsync(
        string studentCode,
        long tenantId);

    Task<Student?> GetByIdForUpdateAsync(
        long studentId,
        long tenantId);

    Task<List<Student>> GetAllAsync(
        long tenantId);

    Task UpdateAsync(Student student);

    Task UpdateProfileAsync(Student student);
    
    Task<bool> DeactivateAsync(long studentId, long tenantId);

    Task<bool> ReactivateAsync(long studentId, long tenantId);
    
        
}