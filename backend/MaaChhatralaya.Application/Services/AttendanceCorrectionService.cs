using System.Text.Json;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class AttendanceCorrectionService(
    IAttendanceRepository repository,
    IStudentRepository students,
    IBranchRepository branches,
    IHostelRepository hostels,
    IRbacAdministrationRepository accounts,
    ICurrentUserService currentUser,
    IAuditLogService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IAttendanceCorrectionService
{
    public async Task<Attendance?> CorrectAsync(long attendanceId, CorrectAttendanceRequest request)
    {
        Attendance? result = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await RequireCorrectorAsync();
            var attendance = await GetAttendanceAsync(attendanceId);
            if (attendance.Version != request.ExpectedVersion)
            {
                throw new BusinessRuleException(IAttendanceRepository.VersionConflictMessage);
            }

            var isPresent = request.IsPresent!.Value;
            var remarks = request.Remarks ?? attendance.Remarks;
            if (isPresent == attendance.IsPresent && remarks == attendance.Remarks)
            {
                return;
            }

            var student = await students.GetByIdAsync(attendance.StudentId, attendance.TenantId);
            var branch = student is null
                ? null
                : await branches.GetByIdAsync(student.BranchId, attendance.TenantId);
            var hostel = branch?.HostelId is long hostelId
                ? await hostels.GetByIdAsync(hostelId, attendance.TenantId)
                : null;
            var correction = new AttendanceCorrection
            {
                TenantId = attendance.TenantId,
                AttendanceId = attendance.AttendanceId,
                Version = attendance.Version + 1,
                OldIsPresent = attendance.IsPresent,
                NewIsPresent = isPresent,
                OldRemarks = attendance.Remarks,
                NewRemarks = remarks,
                Reason = request.Reason.Trim(),
                CorrectedByUserId = currentUser.UserId,
                CorrectedAtUtc = clock.GetUtcNow().UtcDateTime,
                HostelIdAtCorrection = hostel?.HostelId,
                TimeZoneAtCorrection = hostel?.TimeZone
            };

            // StudentId, AttendanceDate and CreatedAt are deliberately left as recorded.
            attendance.IsPresent = isPresent;
            attendance.Remarks = remarks;
            attendance.Version = correction.Version;
            await repository.AddCorrectionAsync(correction);
            await repository.SaveChangesAsync();

            await audit.LogAsync("Attendance", "Correct", "Attendance", attendance.AttendanceId,
                JsonSerializer.Serialize(new
                {
                    correction.Version,
                    Before = new { IsPresent = correction.OldIsPresent, Remarks = correction.OldRemarks },
                    After = new { IsPresent = correction.NewIsPresent, Remarks = correction.NewRemarks },
                    correction.Reason
                }));
            result = attendance;
        });
        return result;
    }

    public async Task<List<AttendanceCorrection>> GetHistoryAsync(long attendanceId)
    {
        await RequireCorrectorAsync();
        var attendance = await GetAttendanceAsync(attendanceId);
        return await repository.GetCorrectionsAsync(attendance.TenantId, attendance.AttendanceId);
    }

    // Delegated staff correction stays disabled until Hostel/Branch scope is enforced, so a
    // permission grant alone is not enough: the caller must hold a system ADMIN or SUPER_ADMIN role.
    private async Task RequireCorrectorAsync()
    {
        var actor = await accounts.GetUserAsync(currentUser.TenantId, currentUser.UserId);
        if (actor is not { IsActive: true } || actor.RoleId != currentUser.RoleId ||
            actor.Role is not { TenantId: null, IsSystemRole: true, RoleCode: "ADMIN" or "SUPER_ADMIN" })
        {
            throw new ForbiddenException("Only an ADMIN or SUPER_ADMIN can correct attendance.");
        }
    }

    private async Task<Attendance> GetAttendanceAsync(long attendanceId) =>
        await repository.GetByIdAsync(attendanceId, currentUser.TenantId)
        ?? throw new NotFoundException("Attendance record not found.");
}
