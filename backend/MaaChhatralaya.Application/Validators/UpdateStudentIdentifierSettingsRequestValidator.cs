using System.Globalization;
using FluentValidation;
using MaaChhatralaya.Application.DTOs.Students;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.Application.Validators;

public sealed class UpdateStudentIdentifierSettingsRequestValidator
    : AbstractValidator<UpdateStudentIdentifierSettingsRequest>
{
    public UpdateStudentIdentifierSettingsRequestValidator()
    {
        RuleFor(request => request.Prefix)
            .Must(NumberSeries.IsValidPrefix)
            .WithMessage("Prefix must contain 1 to 20 uppercase letters or digits, with hyphens only between nonempty segments.");

        RuleFor(request => request.ConfigurationVersion)
            .Must(value => long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version) && version > 0)
            .WithMessage("Configuration version must be a positive integer.");
    }
}
