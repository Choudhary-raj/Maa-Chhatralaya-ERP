using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Common;

/// <summary>
/// Hostel-local calendar dates. Event timestamps stay in UTC; only the calendar date that
/// an instant belongs to depends on the time zone.
/// </summary>
public static class HostelTimeZone
{
    public static bool IsValidIanaId(string? id)
    {
        // Windows finds names in any letter case but Linux does not, so require the exact name.
        if (string.IsNullOrWhiteSpace(id) || id.Length > Hostel.MaxTimeZoneLength ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) || zone.Id != id)
        {
            return false;
        }

        // The runtime also resolves Windows names such as "India Standard Time"; reject those.
        // "UTC" is both a Windows name and a valid IANA name.
        return id == "UTC" || !TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out _);
    }

    /// <summary>
    /// The calendar date of an instant in the zone, labelled as midnight UTC, which is how
    /// attendance dates are stored.
    /// </summary>
    public static DateTime LocalDate(DateTimeOffset instant, string zoneId)
    {
        var local = TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(zoneId));
        return DateTime.SpecifyKind(local.Date, DateTimeKind.Utc);
    }

    /// <summary>Today in the default zone.</summary>
    public static DateTime Today(TimeProvider clock) =>
        LocalDate(clock.GetUtcNow(), Hostel.DefaultTimeZone);
}
