using MaaChhatralaya.Application.DTOs.Attendance;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IAttendanceCorrectionService
{
    /// <summary>Returns the corrected record, or null when the request changes nothing.</summary>
    Task<Attendance?> CorrectAsync(long attendanceId, CorrectAttendanceRequest request);

    Task<List<AttendanceCorrection>> GetHistoryAsync(long attendanceId);
}
