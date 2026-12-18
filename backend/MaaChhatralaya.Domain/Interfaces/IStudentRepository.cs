using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.ReadModels;

namespace MaaChhatralaya.Domain.Interfaces;

public interface IStudentRepository
{
    /// <summary>
    /// One page of the tenant's students, filtered and ordered in the database (StudentCode, then StudentId), so the
    /// full student set is never loaded. Only the tenant's own students, branches, rooms and beds are read.
    /// </summary>
    Task<StudentListPage> GetPageAsync(
        long tenantId,
        StudentListFilter filter);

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