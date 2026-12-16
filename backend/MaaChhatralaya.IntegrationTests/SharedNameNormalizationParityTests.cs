using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Proves the shared NameNormalizer keeps hostel behaviour byte-identical and that
/// wing names follow the same rules: the .NET normalizer matches the migrated
/// NormalizedWingName generated column exactly as it does for hostels.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class SharedNameNormalizationParityTests
{
    // The literal HostelNameNormalizer.PostgresComputedColumnSql held before the
    // shared normalizer existed (migration 20261214161110). Copied, not computed.
    private const string OriginalHostelSql =
        "lower(regexp_replace(regexp_replace(\"HostelName\", '^[" +
        @"\u0009-\u000D\u0020\u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000" +
        "]+|[" +
        @"\u0009-\u000D\u0020\u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000" +
        "]+$', '', 'g'), '[" +
        @"\u0009-\u000D\u0020\u0085\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000" +
        "]+', ' ', 'g'))";

    private static readonly int[] ApprovedWhitespace =
    [
        0x0009, 0x000A, 0x000B, 0x000C, 0x000D, 0x0020, 0x0085, 0x00A0, 0x1680,
        0x2000, 0x2001, 0x2002, 0x2003, 0x2004, 0x2005, 0x2006, 0x2007, 0x2008,
        0x2009, 0x200A, 0x2028, 0x2029, 0x202F, 0x205F, 0x3000
    ];

    // Same pinned PostgreSQL lower() vs ToLowerInvariant divergence as for hostels.
    private static readonly int[] KnownCaseFoldingDivergence =
    [
        .. Enumerable.Range(0x24B6, 26),
        0x2C2F, 0xA7C0, 0xA7C7, 0xA7C9, 0xA7D0, 0xA7D6, 0xA7D8, 0xA7F5
    ];

    private readonly PostgresFixture _fixture;

    public SharedNameNormalizationParityTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Hostel_sql_is_byte_identical_to_the_original_literal()
    {
        Assert.Equal(OriginalHostelSql, HostelNameNormalizer.PostgresComputedColumnSql);
        Assert.Equal(OriginalHostelSql, NameNormalizer.PostgresComputedColumnSql("HostelName"));
        Assert.Equal(
            NameNormalizer.WhitespaceCharacterClass,
            HostelNameNormalizer.WhitespaceCharacterClass);
    }

    [Fact]
    public void Wing_sql_differs_from_hostel_sql_only_by_column_name()
    {
        Assert.Equal(
            OriginalHostelSql.Replace("\"HostelName\"", "\"WingName\"", StringComparison.Ordinal),
            WingNameNormalizer.PostgresComputedColumnSql);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Wing\"Name")]
    [InlineData("WingName; DROP TABLE x")]
    [InlineData("1Wing")]
    [InlineData("Wing Name")]
    public void Computed_sql_rejects_non_identifier_column_names(string columnName)
    {
        Assert.Throws<ArgumentException>(
            () => NameNormalizer.PostgresComputedColumnSql(columnName));
    }

    [Fact]
    public async Task Model_uses_shared_sql_for_both_columns_without_pending_changes()
    {
        await using var context = _fixture.CreateDbContext();

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Equal(
            HostelNameNormalizer.PostgresComputedColumnSql,
            context.Model.FindEntityType(typeof(Hostel))!
                .FindProperty("NormalizedHostelName")!
                .GetComputedColumnSql());
        Assert.Equal(
            WingNameNormalizer.PostgresComputedColumnSql,
            context.Model.FindEntityType(typeof(Wing))!
                .FindProperty("NormalizedWingName")!
                .GetComputedColumnSql());
    }

    [Theory]
    [InlineData("  North   Wing ", "north wing")]
    [InlineData("\tNORTH\u00A0wing\u2003", "north wing")]
    [InlineData("\u0130STANBUL Wing", "istanbul wing")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void Hostel_and_wing_normalizers_apply_identical_rules(
        string? value,
        string expected)
    {
        Assert.Equal(expected, NameNormalizer.Normalize(value));
        Assert.Equal(expected, HostelNameNormalizer.Normalize(value));
        Assert.Equal(expected, WingNameNormalizer.Normalize(value));
    }

    [Fact]
    public void Shared_whitespace_class_is_exactly_the_approved_25_characters()
    {
        var classRegex = new System.Text.RegularExpressions.Regex(
            "^[" + NameNormalizer.WhitespaceCharacterClass + "]$");
        var matchedByClass = Enumerable.Range(1, 0xFFFD)
            .Where(codePoint => codePoint is < 0xD800 or > 0xDFFF)
            .Where(codePoint => classRegex.IsMatch(((char)codePoint).ToString()))
            .ToArray();

        Assert.Equal(25, ApprovedWhitespace.Length);
        Assert.Equal(ApprovedWhitespace, matchedByClass);
    }

    [Fact]
    public async Task Every_approved_whitespace_character_normalizes_identically_for_wings()
    {
        var samples = new List<string>();
        foreach (var codePoint in ApprovedWhitespace)
        {
            var ws = ((char)codePoint).ToString();
            samples.Add($"{ws}North{ws}{ws}Wing{ws}");
            samples.Add($"North{ws}Wing");
            samples.Add(ws + ws);
        }

        foreach (var (input, database) in await NormalizeWingNamesInDatabaseAsync(samples))
        {
            Assert.Equal(database, WingNameNormalizer.Normalize(input));
        }

        Assert.All(
            ApprovedWhitespace,
            codePoint => Assert.Equal(
                "north wing",
                WingNameNormalizer.Normalize(
                    $"{(char)codePoint}North{(char)codePoint}Wing{(char)codePoint}")));
    }

    [Theory]
    [InlineData("A Wing")]
    [InlineData("  BLOCK   b ")]
    [InlineData("\u092E\u093E\u0901 \u0935\u093F\u0902\u0917")]
    [InlineData("\u0130STANBUL Wing")]
    [InlineData("\u00C9AST\u00A0W\u00CDNG")]
    [InlineData("North\u200BWing")]
    [InlineData("\uFEFFNorth Wing")]
    public async Task Representative_wing_names_normalize_identically(string input)
    {
        var (_, database) = Assert.Single(await NormalizeWingNamesInDatabaseAsync([input]));

        Assert.Equal(database, WingNameNormalizer.Normalize(input));
    }

    [Fact]
    public async Task Every_bmp_character_matches_for_wings_except_pinned_divergence()
    {
        var samples = Enumerable.Range(1, 0xFFFD)
            .Where(codePoint => codePoint is < 0xD800 or > 0xDFFF)
            .Select(codePoint => ((char)codePoint).ToString())
            .ToList();

        var mismatches = (await NormalizeWingNamesInDatabaseAsync(samples))
            .Where(pair => pair.Database != WingNameNormalizer.Normalize(pair.Input))
            .Select(pair => (int)pair.Input[0])
            .ToArray();

        Assert.Equal(KnownCaseFoldingDivergence, mismatches);
    }

    [Fact]
    public async Task Stored_wing_and_hostel_columns_hold_the_same_normalized_value()
    {
        await _fixture.ResetAndSeedAsync();
        const string raw = "\u00A0 Maa\u2003\u2003CHHATRALAYA\t";
        await using var context = _fixture.CreateDbContext();
        context.Hostels.Add(new Hostel
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            HostelName = raw,
            HostelCode = "PARITY",
            Address = "Parity",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        context.Wings.Add(new Wing
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            BranchId = _fixture.Data.StudentA.BranchId,
            WingName = raw,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var hostel = await context.Hostels
            .Select(x => EF.Property<string>(x, "NormalizedHostelName"))
            .SingleAsync();
        var wing = await context.Wings
            .Select(x => EF.Property<string>(x, "NormalizedWingName"))
            .SingleAsync();

        Assert.Equal("maa chhatralaya", hostel);
        Assert.Equal(hostel, wing);
        Assert.Equal(wing, WingNameNormalizer.Normalize(raw));
    }

    private async Task<List<(string Input, string Database)>> NormalizeWingNamesInDatabaseAsync(
        IReadOnlyList<string> inputs)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        string expression;
        await using (var lookup = new NpgsqlCommand(
            """
            SELECT generation_expression
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = 'Wings'
              AND column_name = 'NormalizedWingName'
            """,
            connection))
        {
            expression = (string)(await lookup.ExecuteScalarAsync())!;
        }

        await using var command = new NpgsqlCommand(
            $"""
            SELECT t.ordinal, {expression}
            FROM unnest(@inputs) WITH ORDINALITY AS t("WingName", ordinal)
            ORDER BY t.ordinal
            """,
            connection);
        command.Parameters.AddWithValue("inputs", inputs.ToArray());

        var results = new List<(string, string)>(inputs.Count);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var index = (int)reader.GetInt64(0) - 1;
            results.Add((inputs[index], reader.GetString(1)));
        }

        Assert.Equal(inputs.Count, results.Count);
        return results;
    }
}
