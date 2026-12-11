namespace MaaChhatralaya.Domain.Entities;

public class Visitor
{
    public long VisitorId { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public string VisitorName { get; set; }
        = string.Empty;

    public string MobileNumber { get; set; }
        = string.Empty;

    public string Relation { get; set; }
        = string.Empty;

    public DateTime EntryTime { get; set; }

    public DateTime? ExitTime { get; set; }

    public string Remarks { get; set; }
        = string.Empty;

    public bool IsInsideCampus { get; set; }

    public DateTime CreatedAt { get; set; }
}