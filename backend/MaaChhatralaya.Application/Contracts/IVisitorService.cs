using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Contracts;

public interface IVisitorService
{
    Task CheckInAsync(
        Visitor visitor);

    Task CheckOutAsync(
        long visitorId);

    Task<Visitor?> GetByIdAsync(
        long visitorId);

    Task<List<Visitor>>
        GetByStudentIdAsync(
            long studentId);
}