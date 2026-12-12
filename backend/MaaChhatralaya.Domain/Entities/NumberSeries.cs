using MaaChhatralaya.Domain.Enums;
using System.Text.RegularExpressions;

namespace MaaChhatralaya.Domain.Entities;

public sealed class NumberSeries
{
    public long NumberSeriesId { get; set; }

    public long TenantId { get; set; }

    public IdentifierType IdentifierType { get; set; }

    public string Prefix { get; set; } = string.Empty;

    public long LastNumber { get; set; }

    public long ConfigurationVersion { get; set; } = 1;

    public static bool IsValidPrefix(string? prefix) =>
        prefix is { Length: > 0 and <= 20 } &&
        Regex.IsMatch(prefix, @"\A[A-Z0-9]+(-[A-Z0-9]+)*\z",
            RegexOptions.CultureInvariant);
}
