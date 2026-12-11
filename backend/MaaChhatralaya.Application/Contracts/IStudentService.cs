using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IStudentService
{
    Task CreateAsync(Student student);

    Task<Student?> GetByIdAsync(
        long studentId);

    Task<List<Student>> GetAllAsync();

    Task UpdateAsync(Student student);

    Task DeactivateAsync(Student student);
    
}