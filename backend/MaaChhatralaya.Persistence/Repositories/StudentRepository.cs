using Microsoft.EntityFrameworkCore;

using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Domain.ReadModels;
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

    public async Task<StudentListPage> GetPageAsync(
        long tenantId,
        StudentListFilter filter)
    {
        var students = _context.Students
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId);

        if (filter.BranchId is long branchId)
        {
            students = students.Where(x => x.BranchId == branchId);
        }

        if (filter.IsActive is bool isActive)
        {
            students = students.Where(x => x.IsActive == isActive);
        }

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            // Case-insensitive "contains" on name or code; LIKE wildcards in the text are matched literally.
            var pattern = "%" + search
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_") + "%";
            students = students.Where(x =>
                EF.Functions.ILike(x.FullName, pattern, "\\") ||
                EF.Functions.ILike(x.StudentCode, pattern, "\\"));
        }

        // The joins are one-to-one lookups by primary key, so they never change the number of rows.
        var total = await students.CountAsync();

        var items = await (
                from student in students
                join branch in _context.Branches.Where(x => x.TenantId == tenantId)
                    on student.BranchId equals branch.BranchId into branches
                from branch in branches.DefaultIfEmpty()
                join room in _context.Rooms.Where(x => x.TenantId == tenantId)
                    on student.RoomId equals room.RoomId into rooms
                from room in rooms.DefaultIfEmpty()
                join bed in _context.Beds.Where(x => x.TenantId == tenantId)
                    on student.BedId equals bed.BedId into beds
                from bed in beds.DefaultIfEmpty()
                orderby student.StudentCode, student.StudentId
                select new StudentListItem(
                    student.StudentId,
                    student.StudentCode,
                    student.FullName,
                    student.BranchId,
                    branch.BranchName,
                    student.RoomId,
                    room.RoomNumber,
                    student.BedId,
                    bed.BedNumber,
                    student.IsActive))
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new StudentListPage(items, total);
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

    // A transfer flushes its allocation change here; map an active-allocation index violation to 409.
    await BedAllocationConflicts.SaveAsync(_context);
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