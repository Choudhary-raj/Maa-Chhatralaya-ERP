using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.NumberSeries;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class EmployeeNumberSeriesProvisioningService
    : IEmployeeNumberSeriesProvisioningService
{
    private readonly INumberSeriesRepository _numberSeriesRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IBackgroundTenantExecutionContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeNumberSeriesProvisioningService(
        INumberSeriesRepository numberSeriesRepository,
        ITenantRepository tenantRepository,
        IBackgroundTenantExecutionContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _numberSeriesRepository = numberSeriesRepository;
        _tenantRepository = tenantRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<EmployeeNumberSeriesProvisioningResult> ProvisionAsync(
        long tenantId)
    {
        if (tenantId <= 0)
        {
            throw new BusinessRuleException(
                "A valid tenant is required to provision an Employee number series.");
        }

        _tenantContext.SetTenantId(tenantId);

        EmployeeNumberSeriesProvisioningResult? result = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await _tenantRepository.GetByIdAsync(tenantId) is null)
            {
                throw new NotFoundException("Tenant not found.");
            }

            var employeeSeries = await _numberSeriesRepository.GetSeriesAsync(
                IdentifierType.Employee);
            if (employeeSeries is not null)
            {
                result = new EmployeeNumberSeriesProvisioningResult(
                    tenantId,
                    EmployeeNumberSeriesProvisioningStatus.AlreadyExists,
                    employeeSeries.Prefix,
                    employeeSeries.LastNumber);
                return;
            }

            var studentSeries = await _numberSeriesRepository.GetSeriesAsync(
                IdentifierType.Student);
            if (studentSeries is null)
            {
                result = new EmployeeNumberSeriesProvisioningResult(
                    tenantId,
                    EmployeeNumberSeriesProvisioningStatus.StudentSeriesMissing,
                    null,
                    null);
                return;
            }

            await _numberSeriesRepository.CreateSeriesAsync(
                IdentifierType.Employee,
                studentSeries.Prefix);

            employeeSeries = await _numberSeriesRepository.GetSeriesAsync(
                IdentifierType.Employee);
            if (employeeSeries is null ||
                employeeSeries.Prefix != studentSeries.Prefix ||
                employeeSeries.LastNumber != 0)
            {
                throw new InvalidOperationException(
                    "The provisioned Employee number series failed verification.");
            }

            result = new EmployeeNumberSeriesProvisioningResult(
                tenantId,
                EmployeeNumberSeriesProvisioningStatus.Created,
                employeeSeries.Prefix,
                employeeSeries.LastNumber);
        });

        return result
            ?? throw new InvalidOperationException(
                "Employee number series provisioning did not complete.");
    }
}
