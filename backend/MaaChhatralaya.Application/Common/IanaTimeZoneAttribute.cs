using System.ComponentModel.DataAnnotations;

namespace MaaChhatralaya.Application.Common;

/// <summary>An omitted (null) value is allowed; anything else must be an IANA time zone name.</summary>
public sealed class IanaTimeZoneAttribute : ValidationAttribute
{
    public IanaTimeZoneAttribute()
        : base("{0} must be a valid IANA time zone identifier, such as Asia/Kolkata.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is string id && HostelTimeZone.IsValidIanaId(id));
}
