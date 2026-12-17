namespace MaaChhatralaya.Application.Contracts;

/// <summary>Resolves "today" from the time zones of a tenant's hostels.</summary>
public interface IHostelCalendar
{
    /// <summary>
    /// Today for tenant-wide defaults: the zone shared by all active hostels, otherwise the default zone.
    /// </summary>
    Task<DateTime> GetTenantTodayAsync(long tenantId);

    /// <summary>Present records dated today in each student's own hostel zone.</summary>
    Task<int> CountPresentTodayAsync(long tenantId);
}
