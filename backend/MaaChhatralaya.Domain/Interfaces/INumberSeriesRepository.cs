using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;

namespace MaaChhatralaya.Domain.Interfaces;

public interface INumberSeriesRepository
{
    Task<NumberSeries?> GetSeriesAsync(IdentifierType identifierType);

    Task CreateSeriesAsync(IdentifierType identifierType, string prefix);

    Task<bool> UpdateSeriesAsync(IdentifierType identifierType, long expectedLastNumber);

    Task<bool> UpdatePrefixAsync(
        IdentifierType identifierType,
        string prefix,
        long expectedConfigurationVersion);
}
