namespace MaaChhatralaya.Application.Common;

/// <summary>
/// Application-side hostel name normalization. It must produce the same value as
/// the database's stored <c>NormalizedHostelName</c> column, which is built from
/// <see cref="PostgresComputedColumnSql"/>. The rules live in
/// <see cref="NameNormalizer"/>, shared with wing names.
/// </summary>
public static class HostelNameNormalizer
{
    /// <summary>
    /// The approved whitespace set (25 Unicode White_Space code points).
    /// See <see cref="NameNormalizer.WhitespaceCharacterClass"/>.
    /// </summary>
    public const string WhitespaceCharacterClass = NameNormalizer.WhitespaceCharacterClass;

    /// <summary>
    /// The stored computed-column expression. It trims, then collapses whitespace,
    /// then applies PostgreSQL lower(). Migration 20261214161110 contains this exact text.
    /// </summary>
    public static readonly string PostgresComputedColumnSql =
        NameNormalizer.PostgresComputedColumnSql("HostelName");

    public static string Normalize(string? hostelName) =>
        NameNormalizer.Normalize(hostelName);
}
