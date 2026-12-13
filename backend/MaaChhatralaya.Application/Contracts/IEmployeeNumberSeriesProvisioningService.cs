using MaaChhatralaya.Application.DTOs.NumberSeries;

namespace MaaChhatralaya.Application.Contracts;

public interface IEmployeeNumberSeriesProvisioningService
{
    Task<EmployeeNumberSeriesProvisioningResult> ProvisionAsync(long tenantId);
}
