using MaaChhatralaya.Application.DTOs.Recovery;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IRecoveryCaseService
{
    Task CreateAsync(
        CreateRecoveryCaseRequest request);

    Task<List<RecoveryCase>>
        GetAllAsync();

    Task UpdateStatusAsync(
        long id,
        UpdateRecoveryStatusRequest request);

    Task<RecoveryDashboardDto>
    GetDashboardAsync();



}