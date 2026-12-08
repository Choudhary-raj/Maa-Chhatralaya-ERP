namespace MaaChhatralaya.Application.DTOs.Reports;

public sealed class StudentReportDto
{
    public long StudentId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public string HostelName { get; set; } = string.Empty;

    public string WingName { get; set; } = string.Empty;

    public string FloorName { get; set; } = string.Empty;

    public string RoomNumber { get; set; } = string.Empty;

    public string BedNumber { get; set; } = string.Empty;
}