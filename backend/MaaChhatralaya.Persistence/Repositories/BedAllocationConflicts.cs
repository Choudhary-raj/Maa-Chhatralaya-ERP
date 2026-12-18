using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence.Repositories;

/// <summary>
/// Saves changes that may insert an active allocation and maps a violation of the active-allocation
/// unique indexes to the same business conflict the service checks report, so a request that slips
/// past those checks still returns 409 instead of 500.
/// </summary>
internal static class BedAllocationConflicts
{
    public static async Task SaveAsync(DbContext context)
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (UniqueViolation.GetConstraintName(exception) is
                BedAllocationConfiguration.ActiveBedIndex or BedAllocationConfiguration.ActiveStudentIndex)
        {
            throw new BusinessRuleException(
                UniqueViolation.Is(exception, BedAllocationConfiguration.ActiveBedIndex)
                    ? "Bed is already occupied."
                    : "Student already has an active bed.");
        }
    }
}
