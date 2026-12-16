using MaaChhatralaya.Application.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Proves that HostelNameNormalizer and the migrated NormalizedHostelName column
/// produce identical output. The database side evaluates the generation expression
/// actually stored in the migrated schema, not a copy of it.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class HostelNameNormalizationParityTests
{
    private static readonly int[] ApprovedWhitespace =
    [
        0x0009, 0x000A, 0x000B, 0x000C, 0x000D, 0x0020, 0x0085, 0x00A0, 0x1680,
        0x2000, 0x2001, 0x2002, 0x2003, 0x2004, 0x2005, 0x2006, 0x2007, 0x2008,
        0x2009, 0x200A, 0x2028, 0x2029, 0x202F, 0x205F, 0x3000
    ];

    // Characters where PostgreSQL lower() (postgres:16-alpine, en_US.utf8) and
    // .NET ToLowerInvariant still disagree: circled Latin capitals, one Glagolitic
    // capital and recent Latin Extended-D capitals. Pinned so any drift fails.
    private static readonly int[] KnownCaseFoldingDivergence =
    [
        .. Enumerable.Range(0x24B6, 26),
        0x2C2F, 0xA7C0, 0xA7C7, 0xA7C9, 0xA7D0, 0xA7D6, 0xA7D8, 0xA7F5
    ];

    private readonly PostgresFixture _fixture;

    public HostelNameNormalizationParityTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Approved_whitespace_list_is_exactly_the_dotnet_whitespace_set()
    {
        var dotnetWhitespace = Enumerable.Range(0, 0x10000)
            .Where(codePoint => char.IsWhiteSpace((char)codePoint))
            .ToArray();

        Assert.Equal(dotnetWhitespace, ApprovedWhitespace);

        var classRegex = new System.Text.RegularExpressions.Regex(
            "^[" + HostelNameNormalizer.WhitespaceCharacterClass + "]$");
        var matchedByClass = Enumerable.Range(1, 0xFFFD)
            .Where(codePoint => codePoint is < 0xD800 or > 0xDFFF)
            .Where(codePoint => classRegex.IsMatch(((char)codePoint).ToString()))
            .ToArray();

        Assert.Equal(ApprovedWhitespace, matchedByClass);
    }

    [Fact]
    public async Task Every_approved_whitespace_character_normalizes_identically()
    {
        var samples = new List<string>();
        foreach (var codePoint in ApprovedWhitespace)
        {
            var ws = ((char)codePoint).ToString();
            samples.Add($"{ws}North{ws}{ws}Hostel{ws}");
            samples.Add($"North{ws}Hostel");
            samples.Add(ws + ws);
        }

        foreach (var (input, database) in await NormalizeInDatabaseAsync(samples))
        {
            var application = HostelNameNormalizer.Normalize(input);
            Assert.Equal(database, application);
        }

        Assert.All(
            ApprovedWhitespace,
            codePoint => Assert.Equal(
                "north hostel",
                HostelNameNormalizer.Normalize(
                    $"{(char)codePoint}North{(char)codePoint}Hostel{(char)codePoint}")));
    }

    [Theory]
    [InlineData("Maa Chhatralaya")]
    [InlineData("  MAA   chhatralaya ")]
    [InlineData("\u092E\u093E\u0901 \u091B\u093E\u0924\u094D\u0930\u093E\u0932\u092F")]
    [InlineData("\u0130STANBUL Hostel")]
    [InlineData("\u00C9LAN\u00A0R\u00C9SIDENCE")]
    [InlineData("\u039F\u039B\u03A5\u039C\u03A0\u039F\u03A3")]
    [InlineData("\u041C\u041E\u0421\u041A\u0412\u0410\u202F\u0425\u041E\u0421\u0422\u0415\u041B")]
    [InlineData("North\u200BHostel")]
    [InlineData("\uFEFFNorth Hostel")]
    public async Task Representative_names_normalize_identically(string input)
    {
        var (_, database) = Assert.Single(await NormalizeInDatabaseAsync([input]));

        Assert.Equal(database, HostelNameNormalizer.Normalize(input));
    }

    [Fact]
    public async Task Turkish_capital_dotted_i_folds_to_ascii_i_in_both_layers()
    {
        var (_, database) = Assert.Single(await NormalizeInDatabaseAsync(["\u0130"]));

        Assert.Equal("i", database);
        Assert.Equal("i", HostelNameNormalizer.Normalize("\u0130"));
    }

    [Fact]
    public async Task Every_bmp_character_matches_except_pinned_case_folding_divergence()
    {
        var samples = Enumerable.Range(1, 0xFFFD)
            .Where(codePoint => codePoint is < 0xD800 or > 0xDFFF)
            .Select(codePoint => ((char)codePoint).ToString())
            .ToList();

        var mismatches = (await NormalizeInDatabaseAsync(samples))
            .Where(pair => pair.Database != HostelNameNormalizer.Normalize(pair.Input))
            .Select(pair => (int)pair.Input[0])
            .ToArray();

        Assert.Equal(KnownCaseFoldingDivergence, mismatches);
    }

    [Fact]
    public async Task Model_matches_the_patched_migration()
    {
        await using var context = _fixture.CreateDbContext();

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Equal(
            HostelNameNormalizer.PostgresComputedColumnSql,
            context.Model.FindEntityType(typeof(MaaChhatralaya.Domain.Entities.Hostel))!
                .FindProperty("NormalizedHostelName")!
                .GetComputedColumnSql());
    }

    private async Task<List<(string Input, string Database)>> NormalizeInDatabaseAsync(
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
              AND table_name = 'Hostels'
              AND column_name = 'NormalizedHostelName'
            """,
            connection))
        {
            expression = (string)(await lookup.ExecuteScalarAsync())!;
        }

        await using var command = new NpgsqlCommand(
            $"""
            SELECT t.ordinal, {expression}
            FROM unnest(@inputs) WITH ORDINALITY AS t("HostelName", ordinal)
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
