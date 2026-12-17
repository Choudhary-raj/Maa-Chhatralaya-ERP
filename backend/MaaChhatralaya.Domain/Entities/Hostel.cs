namespace MaaChhatralaya.Domain.Entities;

public class Hostel
{
    public const int MaxHostelCodeLength = 45;
    public const int MaxTimeZoneLength = 64;
    public const string DefaultTimeZone = "Asia/Kolkata";

    public long HostelId { get; set; }

    public long TenantId { get; set; }

    public string HostelName { get; set; }
        = string.Empty;

    public string HostelCode { get; set; }
        = string.Empty;

    public string Address { get; set; }
        = string.Empty;

    /// <summary>IANA time zone that defines this hostel's calendar day.</summary>
    public string TimeZone { get; set; }
        = DefaultTimeZone;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}