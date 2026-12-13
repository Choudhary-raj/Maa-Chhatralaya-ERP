using System.Globalization;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;

namespace MaaChhatralaya.Application.Services;

public sealed class BusinessIdentifierGenerator : IBusinessIdentifierGenerator
{
    private readonly INumberSeriesRepository _repository;

    public BusinessIdentifierGenerator(INumberSeriesRepository repository)
    {
        _repository = repository;
    }

    public async Task<string> GenerateAsync(IdentifierType identifierType)
    {
        var typeCode = identifierType switch
        {
            IdentifierType.Student => "STU",
            IdentifierType.Employee => "EMP",
            IdentifierType.Invoice => "INV",
            IdentifierType.Receipt => "REC",
            IdentifierType.Complaint => "CMP",
            IdentifierType.Visitor => "VIS",
            _ => throw new ArgumentOutOfRangeException(nameof(identifierType))
        };

        var series = await _repository.GetSeriesAsync(identifierType)
            ?? throw new NotFoundException("Number series not found.");

        if (series.LastNumber == long.MaxValue)
        {
            throw new BusinessRuleException("The number series is exhausted.");
        }

        var next = series.LastNumber + 1;
        if (!await _repository.UpdateSeriesAsync(identifierType, series.LastNumber))
        {
            throw new BusinessRuleException("The number series changed concurrently.");
        }

        return $"{series.Prefix}-{typeCode}-{next.ToString("D6", CultureInfo.InvariantCulture)}";
    }
}
