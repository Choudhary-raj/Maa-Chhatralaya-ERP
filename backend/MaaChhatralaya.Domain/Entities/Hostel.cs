namespace MaaChhatralaya.Domain.Entities;

public class Hostel
{
    public const int MaxHostelCodeLength = 45;

    public long HostelId { get; set; }

    public long TenantId { get; set; }

    public string HostelName { get; set; }
        = string.Empty;

    public string HostelCode { get; set; }
        = string.Empty;

    public string Address { get; set; }
        = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}