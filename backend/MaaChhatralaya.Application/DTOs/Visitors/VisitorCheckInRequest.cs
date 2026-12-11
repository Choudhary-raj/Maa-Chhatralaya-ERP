namespace MaaChhatralaya.Application.DTOs.Visitors;

public sealed class VisitorCheckInRequest
{
    public long StudentId { get; set; }

    public string VisitorName { get; set; }
        = string.Empty;

    public string MobileNumber { get; set; }
        = string.Empty;

    public string Relation { get; set; }
        = string.Empty;

    public string Remarks { get; set; }
        = string.Empty;
}