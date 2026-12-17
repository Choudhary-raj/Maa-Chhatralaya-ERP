using MaaChhatralaya.Application.DTOs.Tenants;

namespace MaaChhatralaya.Application.Contracts;

public interface IPrimaryAdminService
{
    Task<PrimaryAdminResponse> GetAsync(long tenantId);

    Task<List<PrimaryAdminHistoryEntry>> GetHistoryAsync(long tenantId);

    Task<PrimaryAdminResponse> SetAsync(long tenantId, SetPrimaryAdminRequest request);
}
