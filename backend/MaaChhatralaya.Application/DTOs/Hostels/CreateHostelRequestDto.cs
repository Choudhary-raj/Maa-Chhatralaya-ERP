using System.ComponentModel.DataAnnotations;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.DTOs.Hostels;

public sealed class CreateHostelRequestDto
{
    public long TenantId { get; set; }

    public string HostelName { get; set; }
        = string.Empty;

    [StringLength(Hostel.MaxHostelCodeLength)]
    public string HostelCode { get; set; }
        = string.Empty;

    public string Address { get; set; }
        = string.Empty;

    [IanaTimeZone]
    public string? TimeZone { get; set; }
}