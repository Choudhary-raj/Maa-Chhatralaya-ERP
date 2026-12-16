using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.DTOs.Wings;

public sealed class WingResponse
{
    public long WingId { get; set; }

    public long TenantId { get; set; }

    public long BranchId { get; set; }

    public string WingName { get; set; } = string.Empty;

    public string? WingCode { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public static WingResponse From(Wing wing) => new()
    {
        WingId = wing.WingId,
        TenantId = wing.TenantId,
        BranchId = wing.BranchId,
        WingName = wing.WingName,
        WingCode = wing.WingCode,
        IsActive = wing.IsActive,
        CreatedAt = wing.CreatedAt
    };
}
