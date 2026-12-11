namespace MaaChhatralaya.Application.DTOs.Hostels;

public sealed class CreateHostelRequestDto
{
    public long TenantId { get; set; }

    public string HostelName { get; set; }
        = string.Empty;

    public string HostelCode { get; set; }
        = string.Empty;

    public string Address { get; set; }
        = string.Empty;
}