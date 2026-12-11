namespace MaaChhatralaya.Application.DTOs.Subscriptions;

public sealed class CreateTenantRequest
{
    public string TenantCode { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public string BusinessMode { get; set; } = string.Empty;

    public bool FlatModeEnabled { get; set; }
}
