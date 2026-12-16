using System.Text.RegularExpressions;

namespace MaaChhatralaya.Application.Common;

/// <summary>
/// Shared name normalization for names whose uniqueness is enforced on a stored
/// generated column (hostel names, wing names). The application value produced by
/// <see cref="Normalize"/> must equal the value the database computes from
/// <see cref="PostgresComputedColumnSql"/> for the same input.
/// Rules: trim edge whitespace, collapse internal whitespace runs to one space,
/// then lower-case (PostgreSQL lower() semantics).
/// </summary>
public static partial class NameNormalizer
{
    /// <summary>
    /// The approved whitespace set: every Unicode White_Space character (25 code
    /// points), including NBSP (U+00A0) and narrow NBSP (U+202F). The \uXXXX escapes
    /// are read identically by .NET regular expressions and PostgreSQL ARE regular
    /// expressions, so one class serves both layers.
    /// </summary>
    public const string WhitespaceCharacterClass =
        @"\u0009-\u000D\u0020\u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000";

    private const char TurkishCapitalDottedI = '\u0130';

    [GeneratedRegex(@"\A[" + WhitespaceCharacterClass + @"]+|[" + WhitespaceCharacterClass + @"]+\z")]
    private static partial Regex EdgeWhitespaceRegex();

    [GeneratedRegex("[" + WhitespaceCharacterClass + "]+")]
    private static partial Regex WhitespaceRunRegex();

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex ColumnNameRegex();

    /// <summary>
    /// The stored computed-column expression for <paramref name="columnName"/>. It trims,
    /// then collapses whitespace, then applies PostgreSQL lower(). For "HostelName" the
    /// result is byte-identical to the text in migration 20261214161110; for "WingName"
    /// it is byte-identical to migration 20261216094311.
    /// </summary>
    public static string PostgresComputedColumnSql(string columnName)
    {
        ArgumentNullException.ThrowIfNull(columnName);

        if (!ColumnNameRegex().IsMatch(columnName))
        {
            throw new ArgumentException(
                "Column name must be a plain identifier.",
                nameof(columnName));
        }

        return "lower(regexp_replace(regexp_replace(\"" + columnName + "\", '^[" +
               WhitespaceCharacterClass + "]+|[" + WhitespaceCharacterClass +
               "]+$', '', 'g'), '[" + WhitespaceCharacterClass + "]+', ' ', 'g'))";
    }

    public static string Normalize(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return string.Empty;
        }

        var collapsed = WhitespaceRunRegex().Replace(
            EdgeWhitespaceRegex().Replace(name, string.Empty),
            " ");

        // PostgreSQL lower() maps U+0130 to "i"; ToLowerInvariant leaves it unchanged.
        return collapsed
            .Replace(TurkishCapitalDottedI, 'i')
            .ToLowerInvariant();
    }
}

/// <summary>
/// Wing name normalization (D4: hostel-style). Delegates to <see cref="NameNormalizer"/>.
/// </summary>
public static class WingNameNormalizer
{
    /// <summary>The stored computed-column expression for <c>NormalizedWingName</c>.</summary>
    public static readonly string PostgresComputedColumnSql =
        NameNormalizer.PostgresComputedColumnSql("WingName");

    public static string Normalize(string? wingName) =>
        NameNormalizer.Normalize(wingName);
}
