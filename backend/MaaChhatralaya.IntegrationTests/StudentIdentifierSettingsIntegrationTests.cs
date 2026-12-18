using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class StudentIdentifierSettingsIntegrationTests
{
    private const string SettingsPath = "/api/number-series/student";
    private readonly PostgresFixture _fixture;

    public StudentIdentifierSettingsIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("admin-a", HttpStatusCode.OK)]
    [InlineData("superadmin-a", HttpStatusCode.OK)]
    [InlineData("warden-a", HttpStatusCode.Forbidden)]
    [InlineData("accountant-a", HttpStatusCode.Forbidden)]
    [InlineData("student-a", HttpStatusCode.Forbidden)]
    public async Task Settings_require_admin_or_superadmin(string username, HttpStatusCode expected)
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        var get = await client.GetAsync(SettingsPath);
        var update = await client.PutAsJsonAsync(SettingsPath,
            new { prefix = "NEW", configurationVersion = "1" });

        Assert.Equal(expected, get.StatusCode);
        Assert.Equal(expected, update.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var series = await context.NumberSeries.SingleAsync();
        Assert.Equal(expected == HttpStatusCode.OK ? "NEW" : "MCH", series.Prefix);
    }

    [Fact]
    public async Task Prefix_changes_apply_only_to_future_students_and_the_authenticated_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        // A new admission needs a branch linked to an active hostel.
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId, "MCH");
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantB.TenantId, "OTHER");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var source = _fixture.Data.StudentA;
        var request = new
        {
            branchId = source.BranchId,
            roomId = source.RoomId,
            bedId = source.BedId,
            fullName = "Identifier settings student",
            mobileNumber = "9000000099",
            email = "identifier@integration.test",
            address = "Integration test"
        };

        var initial = await client.GetFromJsonAsync<JsonElement>(SettingsPath);
        Assert.Equal("MCH", initial.GetProperty("data").GetProperty("prefix").GetString());
        Assert.Equal("1", initial.GetProperty("data").GetProperty("configurationVersion").GetString());
        var before = await client.PostAsJsonAsync("/api/Student", request);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal("MCH-STU-000001",
            (await before.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentCode").GetString());

        var afterGeneration = await client.GetFromJsonAsync<JsonElement>(SettingsPath);
        Assert.Equal("1", afterGeneration.GetProperty("data").GetProperty("configurationVersion").GetString());
        var update = await client.PutAsJsonAsync(SettingsPath, new
        {
            prefix = "MCH-2026",
            configurationVersion = "1",
            tenantId = _fixture.Data.TenantB.TenantId,
            lastNumber = 0
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var settings = (await update.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("MCH-2026", settings.GetProperty("prefix").GetString());
        Assert.Equal("2", settings.GetProperty("configurationVersion").GetString());

        var after = await client.PostAsJsonAsync("/api/Student", request);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.Equal("MCH-2026-STU-000002",
            (await after.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentCode").GetString());
        var noChange = await client.PutAsJsonAsync(SettingsPath,
            new { prefix = "MCH-2026", configurationVersion = "2" });
        Assert.Equal(HttpStatusCode.OK, noChange.StatusCode);
        Assert.Equal("2", (await noChange.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data").GetProperty("configurationVersion").GetString());

        await using var context = _fixture.CreateDbContext();
        var codes = await context.Students
            .Where(student => student.FullName == "Identifier settings student")
            .OrderBy(student => student.StudentId)
            .Select(student => student.StudentCode)
            .ToListAsync();
        Assert.Equal(new[] { "MCH-STU-000001", "MCH-2026-STU-000002" }, codes);
        Assert.Equal("SEED-STU-000001", (await context.Students.SingleAsync(
            student => student.StudentId == source.StudentId)).StudentCode);
        var current = await context.NumberSeries.SingleAsync();
        Assert.Equal(2, current.LastNumber);
        var audit = await context.AuditLogs.SingleAsync(
            item => item.ModuleName == "StudentIdentifierSettings" && item.ActionName == "Update");
        Assert.Equal(_fixture.Data.Users["admin-a"].UserId, audit.UserId);
        Assert.Equal(current.NumberSeriesId, audit.EntityId);
        Assert.Contains("MCH", audit.Description);
        Assert.Contains("MCH-2026", audit.Description);
        await using var foreign = _fixture.CreateDbContextForTenant(_fixture.Data.TenantB.TenantId);
        var foreignSeries = await foreign.NumberSeries.SingleAsync();
        Assert.Equal("OTHER", foreignSeries.Prefix);
        Assert.Equal(0, foreignSeries.LastNumber);
        Assert.Equal(1, foreignSeries.ConfigurationVersion);
    }

    [Fact]
    public async Task Concurrent_edits_with_the_same_version_have_only_one_winner()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var results = await Task.WhenAll(
            client.PutAsJsonAsync(SettingsPath, new { prefix = "ONE", configurationVersion = "1" }),
            client.PutAsJsonAsync(SettingsPath, new { prefix = "TWO", configurationVersion = "1" }));

        Assert.Single(results, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, response => response.StatusCode == HttpStatusCode.Conflict);
        await using var context = _fixture.CreateDbContext();
        var series = await context.NumberSeries.SingleAsync();
        Assert.Contains(series.Prefix, new[] { "ONE", "TWO" });
        Assert.Equal(2, series.ConfigurationVersion);
        Assert.Equal(0, series.LastNumber);
        Assert.Single(await context.AuditLogs.Where(
            item => item.ModuleName == "StudentIdentifierSettings").ToListAsync());
    }

    [Fact]
    public async Task Concurrent_student_creation_and_prefix_update_keep_a_consistent_sequence()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.LinkBranchToHostelAsync(_fixture.Data.TenantA.TenantId, _fixture.Data.StudentA.BranchId);
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var source = _fixture.Data.StudentA;

        var create = client.PostAsJsonAsync("/api/Student", new
        {
            branchId = source.BranchId,
            roomId = source.RoomId,
            bedId = source.BedId,
            fullName = "Concurrent settings student",
            mobileNumber = "9000000098",
            email = "concurrent-identifier@integration.test",
            address = "Integration test"
        });
        var update = client.PutAsJsonAsync(SettingsPath,
            new { prefix = "NEW", configurationVersion = "1" });
        var responses = await Task.WhenAll(create, update);

        Assert.Equal(HttpStatusCode.OK, responses[0].StatusCode);
        Assert.Equal(HttpStatusCode.OK, responses[1].StatusCode);
        var code = (await responses[0].Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("studentCode").GetString();
        Assert.Contains(code, new[] { "MCH-STU-000001", "NEW-STU-000001" });
        await using var context = _fixture.CreateDbContext();
        var series = await context.NumberSeries.SingleAsync();
        Assert.Equal("NEW", series.Prefix);
        Assert.Equal(1, series.LastNumber);
        Assert.Equal(2, series.ConfigurationVersion);
        Assert.Equal(code, (await context.Students.SingleAsync(
            student => student.FullName == "Concurrent settings student")).StudentCode);
    }

    [Theory]
    [InlineData("-")]
    [InlineData("MCH--HOSTEL")]
    [InlineData("MCH_")]
    [InlineData("MCH SPACE")]
    [InlineData("mch")]
    [InlineData("123456789012345678901")]
    public async Task Invalid_prefix_is_rejected_without_changes(string prefix)
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var response = await client.PutAsJsonAsync(SettingsPath,
            new { prefix, configurationVersion = "1" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var series = await context.NumberSeries.SingleAsync();
        Assert.Equal("MCH", series.Prefix);
        Assert.Equal(1, series.ConfigurationVersion);
        Assert.False(await context.AuditLogs.AnyAsync(item => item.ModuleName == "StudentIdentifierSettings"));
    }

    [Fact]
    public async Task Missing_series_and_invalid_version_are_reported()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantB.TenantId, "FOREIGN");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(SettingsPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(SettingsPath,
            new { prefix = "MCH", configurationVersion = "1" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(SettingsPath,
            new { prefix = "MCH", configurationVersion = "0" })).StatusCode);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(SettingsPath)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" 1")]
    [InlineData("-1")]
    [InlineData("9223372036854775808")]
    public async Task Invalid_version_is_rejected(string version)
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var response = await client.PutAsJsonAsync(SettingsPath,
            new { prefix = "NEW", configurationVersion = version });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var series = await context.NumberSeries.SingleAsync();
        Assert.Equal("MCH", series.Prefix);
        Assert.Equal(1, series.ConfigurationVersion);
    }

    [Fact]
    public async Task Audit_failure_rolls_back_prefix_and_version()
    {
        await _fixture.ResetAndSeedAsync();
        await _fixture.ProvisionStudentSeriesAsync(_fixture.Data.TenantA.TenantId);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var authenticated = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var failingAudit = new FailingAuditLogService();
        using var failingFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IAuditLogService>(failingAudit)));
        using var client = failingFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = authenticated.DefaultRequestHeaders.Authorization;

        var response = await client.PutAsJsonAsync(SettingsPath,
            new { prefix = "NEW", configurationVersion = "1" });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(failingAudit.EntityId > 0);
        await using var context = _fixture.CreateDbContext();
        var series = await context.NumberSeries.SingleAsync();
        Assert.Equal("MCH", series.Prefix);
        Assert.Equal(1, series.ConfigurationVersion);
        Assert.Equal(0, series.LastNumber);
    }

    private sealed class FailingAuditLogService : IAuditLogService
    {
        public long EntityId { get; private set; }

        public Task LogAsync(string moduleName, string actionName, string entityName,
            long entityId, string description)
        {
            EntityId = entityId;
            throw new InvalidOperationException("Simulated audit failure.");
        }

        public Task LogForUserAsync(long userId, long tenantId, string moduleName,
            string actionName, string entityName, long entityId, string description) =>
            throw new NotSupportedException();

        public Task<List<AuditLog>> GetRecentAsync() => throw new NotSupportedException();
    }
}
