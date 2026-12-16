using System.Text.RegularExpressions;

namespace MaaChhatralaya.Application.Common;

/// <summary>
/// Application-side hostel name normalization. It must produce the same value as
/// the database's stored <c>NormalizedHostelName</c> column, which is built from
/// <see cref="PostgresComputedColumnSql"/>.
/// </summary>
public static partial class HostelNameNormalizer
{
    /// <summary>
    /// The approved whitespace set: every Unicode White_Space character (25 code
    /// points), including NBSP (U+00A0) and narrow NBSP (U+202F). The \uXXXX escapes
    /// are read identically by .NET regular expressions and PostgreSQL ARE regular
    /// expressions, so one class serves both layers.
    /// </summary>
    public const string WhitespaceCharacterClass =
        @"\u0009-\u000D\u0020\u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000";

    /// <summary>
    /// The stored computed-column expression. It trims, then collapses whitespace,
    /// then applies PostgreSQL lower(). Migration 20261214161110 contains this exact text.
    /// </summary>
    public const string PostgresComputedColumnSql =
        "lower(regexp_replace(regexp_replace(\"HostelName\", '^[" + WhitespaceCharacterClass +
        "]+|[" + WhitespaceCharacterClass + "]+$', '', 'g'), '[" + WhitespaceCharacterClass +
        "]+', ' ', 'g'))";

    private const char TurkishCapitalDottedI = '\u0130';

    [GeneratedRegex(@"\A[" + WhitespaceCharacterClass + @"]+|[" + WhitespaceCharacterClass + @"]+\z")]
    private static partial Regex EdgeWhitespaceRegex();

    [GeneratedRegex("[" + WhitespaceCharacterClass + "]+")]
    private static partial Regex WhitespaceRunRegex();

    public static string Normalize(string? hostelName)
    {
        if (string.IsNullOrEmpty(hostelName))
        {
            return string.Empty;
        }

        var collapsed = WhitespaceRunRegex().Replace(
            EdgeWhitespaceRegex().Replace(hostelName, string.Empty),
            " ");

        // PostgreSQL lower() maps U+0130 to "i"; ToLowerInvariant leaves it unchanged.
        return collapsed
            .Replace(TurkishCapitalDottedI, 'i')
            .ToLowerInvariant();
    }
}
