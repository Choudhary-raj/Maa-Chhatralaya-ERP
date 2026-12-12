using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Domain.Interfaces;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class BusinessIdentifierGeneratorTests
{
    [Theory]
    [InlineData("MCH", true)]
    [InlineData("MCH-2026", true)]
    [InlineData("BOYS-HOSTEL", true)]
    [InlineData("GIRLS-WING", true)]
    [InlineData("AUR", true)]
    [InlineData("A-B-C", true)]
    [InlineData("12345678901234567890", true)]
    [InlineData("-", false)]
    [InlineData("--", false)]
    [InlineData("MCH--", false)]
    [InlineData("--HOSTEL", false)]
    [InlineData("MCH_", false)]
    [InlineData("MCH SPACE", false)]
    [InlineData("MCH-", false)]
    [InlineData("-MCH", false)]
    [InlineData("MCH--HOSTEL", false)]
    [InlineData("MCH\n", false)]
    [InlineData("mch", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("123456789012345678901", false)]
    public void Prefix_validation_enforces_segment_and_length_rules(string? prefix, bool valid)
    {
        Assert.Equal(valid, NumberSeries.IsValidPrefix(prefix));
    }

    [Theory]
    [InlineData(IdentifierType.Student, "STU")]
    [InlineData(IdentifierType.Employee, "EMP")]
    [InlineData(IdentifierType.Invoice, "INV")]
    [InlineData(IdentifierType.Receipt, "REC")]
    [InlineData(IdentifierType.Complaint, "CMP")]
    [InlineData(IdentifierType.Visitor, "VIS")]
    public async Task Formats_each_type_and_increments(IdentifierType type, string code)
    {
        var repository = new StubRepository();
        var generator = new BusinessIdentifierGenerator(repository);

        Assert.Equal($"MCH-{code}-000001", await generator.GenerateAsync(type));
        Assert.Equal($"MCH-{code}-000002", await generator.GenerateAsync(type));
    }

    [Fact]
    public async Task Missing_or_exhausted_series_does_not_issue_an_identifier()
    {
        var repository = new StubRepository { Series = null };
        var generator = new BusinessIdentifierGenerator(repository);
        await Assert.ThrowsAsync<NotFoundException>(() => generator.GenerateAsync(IdentifierType.Student));

        repository.Series = new NumberSeries { Prefix = "MCH", LastNumber = long.MaxValue };
        await Assert.ThrowsAsync<BusinessRuleException>(() => generator.GenerateAsync(IdentifierType.Student));
        Assert.Equal(0, repository.Updates);
    }

    [Fact]
    public async Task Concurrent_update_failure_is_not_reported_as_success()
    {
        var repository = new StubRepository { UpdateSucceeds = false };
        var generator = new BusinessIdentifierGenerator(repository);
        await Assert.ThrowsAsync<BusinessRuleException>(() => generator.GenerateAsync(IdentifierType.Student));
    }

    private sealed class StubRepository : INumberSeriesRepository
    {
        public NumberSeries? Series { get; set; } = new() { Prefix = "MCH" };
        public bool UpdateSucceeds { get; set; } = true;
        public int Updates { get; private set; }

        public Task<NumberSeries?> GetSeriesAsync(IdentifierType identifierType) =>
            Task.FromResult(Series);

        public Task CreateSeriesAsync(IdentifierType identifierType, string prefix) =>
            throw new NotSupportedException();

        public Task<bool> UpdatePrefixAsync(
            IdentifierType identifierType,
            string prefix,
            long expectedConfigurationVersion) =>
            throw new NotSupportedException();

        public Task<bool> UpdateSeriesAsync(IdentifierType identifierType, long expectedLastNumber)
        {
            Updates++;
            if (UpdateSucceeds)
            {
                Series!.LastNumber = expectedLastNumber + 1;
            }

            return Task.FromResult(UpdateSucceeds);
        }
    }
}
