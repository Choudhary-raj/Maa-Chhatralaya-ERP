using FluentValidation;
using MaaChhatralaya.Application.DTOs.Students;

namespace MaaChhatralaya.Application.Validators;

public sealed class StudentTransferRequestValidator
    : AbstractValidator<StudentTransferRequest>
{
    public StudentTransferRequestValidator()
    {
        RuleFor(request => request.DestinationBedId).GreaterThan(0);
    }
}
