using MaaChhatralaya.Application.DTOs.BalanceTransfer;

namespace MaaChhatralaya.Application.Contracts;

public interface IBalanceTransferService
{
    Task<BalanceTransferPreview> PreviewAsync(long studentId, long sourceBranchId, long destinationBranchId);
    Task<BalanceTransferResponse> ExecuteAsync(long studentId, BalanceTransferRequest request);
}
