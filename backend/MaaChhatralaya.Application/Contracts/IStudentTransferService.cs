using MaaChhatralaya.Application.DTOs.Students;

namespace MaaChhatralaya.Application.Contracts;

public interface IStudentTransferService
{
    Task<StudentTransferResponse> TransferAsync(long studentId, long destinationBedId);
}
