using System.ComponentModel.DataAnnotations;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.DTOs.Attendance;

public sealed class CorrectAttendanceRequest
{
    public const int MaxRemarksLength = 1000;

    [Required]
    public bool? IsPresent { get; set; }

    /// <summary>Omitted keeps the current remarks.</summary>
    [StringLength(MaxRemarksLength)]
    public string? Remarks { get; set; }

    [Required]
    [StringLength(AttendanceCorrection.MaxReasonLength)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>The record's version as the caller last read it.</summary>
    [Required]
    public int? ExpectedVersion { get; set; }
}
