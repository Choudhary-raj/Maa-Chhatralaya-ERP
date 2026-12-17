using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class HostelCalendar(
    IHostelRepository hostelRepository,
    IAttendanceRepository attendanceRepository,
    TimeProvider clock) : IHostelCalendar
{
    public async Task<DateTime> GetTenantTodayAsync(long tenantId)
    {
        var zones = (await hostelRepository.GetAllAsync(tenantId))
            .Where(hostel => hostel.IsActive)
            .Select(hostel => hostel.TimeZone)
            .Distinct()
            .ToList();

        return HostelTimeZone.LocalDate(
            clock.GetUtcNow(),
            zones.Count == 1 ? zones[0] : Hostel.DefaultTimeZone);
    }

    public async Task<int> CountPresentTodayAsync(long tenantId)
    {
        var now = clock.GetUtcNow();
        var todayByHostel = (await hostelRepository.GetAllAsync(tenantId))
            .ToDictionary(
                hostel => hostel.HostelId,
                hostel => HostelTimeZone.LocalDate(now, hostel.TimeZone));
        var fallback = HostelTimeZone.LocalDate(now, Hostel.DefaultTimeZone);
        var dates = todayByHostel.Values.Append(fallback).ToList();

        var records = await attendanceRepository.GetPresentAsync(tenantId, dates.Min(), dates.Max());

        return records.Count(record => record.AttendanceDate.Date ==
            (record.HostelId is long id && todayByHostel.TryGetValue(id, out var today) ? today : fallback));
    }
}
