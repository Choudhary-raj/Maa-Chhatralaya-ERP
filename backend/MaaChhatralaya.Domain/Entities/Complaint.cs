namespace MaaChhatralaya.Domain.Entities;

public class Complaint
{
    public long ComplaintId { get; set; }

    public long TenantId { get; set; }

    public long StudentId { get; set; }

    public string Title { get; set; }
        = string.Empty;

    public string Description { get; set; }
        = string.Empty;

    public string Category { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = "Open";

    public DateTime CreatedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }
}