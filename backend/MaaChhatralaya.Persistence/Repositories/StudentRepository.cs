using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;

namespace MaaChhatralaya.Persistence.Repositories;

public class StudentRepository : IStudentRepository
{
    private readonly HostelDbContext _context;

    public StudentRepository(
        HostelDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Student student)
    {
        await _context.Students.AddAsync(student);

        await _context.SaveChangesAsync();
    }

    public async Task<Student?> GetByIdAsync(
        long studentId,
        long tenantId)
    {
        return await _context.Students
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.TenantId == tenantId);
    }

    public async Task<Student?> GetByCodeAsync(
        string studentCode,
        long tenantId)
    {
        var escapedCode = studentCode
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return await _context.Students
            .SingleOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                EF.Functions.ILike(x.StudentCode, escapedCode, "\\"));
    }

    public Task<Student?> GetByIdForUpdateAsync(
        long studentId,
        long tenantId)
    {
        return _context.Students
            .FromSqlInterpolated(
                $"SELECT * FROM \"Students\" WHERE \"StudentId\" = {studentId} AND \"TenantId\" = {tenantId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    public async Task<List<Student>> GetAllAsync(
        long tenantId)
    {
        return await _context.Students
            .Where(x => x.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task UpdateAsync(
    Student student)
{
    _context.Students.Update(student);

    await _context.SaveChangesAsync();
}

public async Task DeactivateAsync(
    Student student)
{
    student.IsActive = false;

    _context.Students.Update(student);

    await _context.SaveChangesAsync();
}



}