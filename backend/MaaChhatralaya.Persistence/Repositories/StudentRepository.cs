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

public async Task UpdateProfileAsync(
    Student student)
{
    var entry = _context.Entry(student);
    if (entry.State == EntityState.Detached)
    {
        _context.Students.Attach(student);
    }

    entry.Property(item => item.FullName).IsModified = true;
    entry.Property(item => item.MobileNumber).IsModified = true;
    entry.Property(item => item.Email).IsModified = true;
    entry.Property(item => item.Address).IsModified = true;
    await _context.SaveChangesAsync();
}

public async Task<bool> DeactivateAsync(
    long studentId,
    long tenantId)
{
    var updated = await _context.Students
        .Where(item => item.StudentId == studentId && item.TenantId == tenantId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.IsActive, false));
    return updated > 0;
}

public async Task<bool> ReactivateAsync(
    long studentId,
    long tenantId)
{
    var updated = await _context.Students
        .Where(item => item.StudentId == studentId && item.TenantId == tenantId && !item.IsActive)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.IsActive, true));
    return updated > 0;
}



}