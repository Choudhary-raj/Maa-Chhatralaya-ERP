using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public class StudentService : IStudentService
{
    private readonly IStudentRepository _studentRepository;

    private readonly ICurrentUserService _currentUserService;

    public StudentService(
        IStudentRepository studentRepository,
        ICurrentUserService currentUserService)
    {
        _studentRepository = studentRepository;
        _currentUserService = currentUserService;
    }

    public async Task CreateAsync(Student student)
    {
        student.TenantId =
            _currentUserService.TenantId;

        student.IsActive = true;
        student.CreatedAt = DateTime.UtcNow;

        await _studentRepository.AddAsync(student);
    }

    public async Task<Student?> GetByIdAsync(
        long studentId)
    {
        return await _studentRepository.GetByIdAsync(
            studentId,
            _currentUserService.TenantId);
    }

    public async Task<List<Student>> GetAllAsync()
    {
        return await _studentRepository.GetAllAsync(
            _currentUserService.TenantId);
    }
}