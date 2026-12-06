using MaaChhatralaya.Application.DTOs;

namespace MaaChhatralaya.Application.Contracts;

public interface IFinanceService
{
    Task<StudentLedgerDto>
        GetStudentLedgerAsync(
            long studentId);
}