using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Concurrent admissions never share or skip a StudentCode, never exceed the plan quota, and a refused
/// admission leaves no student, number, audit entry or other write. Complements the five-request test
/// in <see cref="StudentTenantIsolationTests"/>.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class StudentAdmissionConcurrencyTests(PostgresFixture fixture)
{
    private const string Name = "Concurrent admission student";

    [Fact]
    public async Task A_burst_of_admissions_gets_distinct_contiguous_codes_and_one_audit_entry_each()
    {
        await StartAsync();
        var a = fixture.Data.StudentA;
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var before = await ExistingStudentsAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 20)
            .Select(index => client.PostAsJsonAsync("/api/Student", Request(a.BranchId, a.RoomId, a.BedId, index))));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var codes = (await CodesAsync(responses)).Order().ToList();
        Assert.Equal(Enumerable.Range(1, 20).Select(number => $"MCH-STU-{number:000000}").Order().ToList(), codes);
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(20, (await verify.NumberSeries.SingleAsync(series =>
            series.TenantId == a.TenantId && series.IdentifierType == IdentifierType.Student)).LastNumber);
        Assert.Equal(20, await verify.Students.CountAsync(item => item.FullName.StartsWith(Name)));
        Assert.Equal(20, await verify.AuditLogs.CountAsync(item => item.ModuleName == "Student" && item.ActionName == "Create"));
        Assert.Equal(before, await ExistingStudentsAsync());
    }

    [Fact]
    public async Task Refused_admissions_in_the_same_burst_leave_no_gap_and_no_trace()
    {
        await StartAsync();
        var a = fixture.Data.StudentA;
        var inactiveBed = await AddInactiveBedAsync();
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var before = await ExistingStudentsAsync();

        var valid = Enumerable.Range(1, 8)
            .Select(index => client.PostAsJsonAsync("/api/Student", Request(a.BranchId, a.RoomId, a.BedId, index)));
        var inactive = Enumerable.Range(101, 4)
            .Select(index => client.PostAsJsonAsync("/api/Student", Request(a.BranchId, a.RoomId, inactiveBed, index)));
        var foreign = Enumerable.Range(201, 4)
            .Select(index => client.PostAsJsonAsync("/api/Student",
                Request(a.BranchId, a.RoomId, fixture.Data.StudentB.BedId, index)));
        var accepted = await Task.WhenAll(valid);
        var refused = await Task.WhenAll(inactive.Concat(foreign));

        Assert.All(accepted, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(4, refused.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(4, refused.Count(response => response.StatusCode == HttpStatusCode.NotFound));
        Assert.Equal(Enumerable.Range(1, 8).Select(number => $"MCH-STU-{number:000000}").Order().ToList(),
            (await CodesAsync(accepted)).Order().ToList());
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(8, (await verify.NumberSeries.SingleAsync(series =>
            series.TenantId == a.TenantId && series.IdentifierType == IdentifierType.Student)).LastNumber);
        Assert.Equal(8, await verify.Students.CountAsync(item => item.FullName.StartsWith(Name)));
        Assert.Equal(8, await verify.AuditLogs.CountAsync(item => item.ModuleName == "Student" && item.ActionName == "Create"));
        Assert.Equal(before, await ExistingStudentsAsync());
    }

    [Fact]
    public async Task Two_tenants_admitting_at_once_keep_independent_series()
    {
        await StartAsync();
        var a = fixture.Data.StudentA;
        var b = fixture.Data.StudentB;
        await fixture.LinkBranchToHostelAsync(b.TenantId, b.BranchId);
        await fixture.ProvisionStudentSeriesAsync(b.TenantId, "BEE");
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["superadmin-b"]);

        var forA = Enumerable.Range(1, 6)
            .Select(index => clientA.PostAsJsonAsync("/api/Student", Request(a.BranchId, a.RoomId, a.BedId, index)));
        var forB = Enumerable.Range(1, 6)
            .Select(index => clientB.PostAsJsonAsync("/api/Student", Request(b.BranchId, b.RoomId, b.BedId, index)));
        var all = await Task.WhenAll(forA.Concat(forB));

        Assert.All(all, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var codes = (await CodesAsync(all)).ToList();
        Assert.Equal(Enumerable.Range(1, 6).Select(number => $"MCH-STU-{number:000000}").Order().ToList(),
            codes.Where(code => code.StartsWith("MCH-")).Order().ToList());
        Assert.Equal(Enumerable.Range(1, 6).Select(number => $"BEE-STU-{number:000000}").Order().ToList(),
            codes.Where(code => code.StartsWith("BEE-")).Order().ToList());
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(6, await verify.Students.IgnoreQueryFilters().CountAsync(item => item.TenantId == a.TenantId && item.FullName.StartsWith(Name)));
        Assert.Equal(6, await verify.Students.IgnoreQueryFilters().CountAsync(item => item.TenantId == b.TenantId && item.FullName.StartsWith(Name)));
    }

    [Fact]
    public async Task Concurrent_admissions_cannot_exceed_the_plan_quota_and_the_rest_leave_no_trace()
    {
        await StartAsync();
        var a = fixture.Data.StudentA;
        int existing;
        await using (var context = fixture.CreateDbContext())
        {
            existing = await context.Students.CountAsync(item => item.TenantId == a.TenantId && item.IsActive);
            await context.SubscriptionPlans.Where(plan => plan.SubscriptionPlanId == 1)
                .ExecuteUpdateAsync(set => set.SetProperty(plan => plan.MaxStudents, existing + 3));
            await context.TenantSubscriptions.Where(item => item.TenantId == a.TenantId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(item => item.Status, "Active")
                    .SetProperty(item => item.NewStatus, "Active")
                    .SetProperty(item => item.SubscriptionPlanId, 1L)
                    .SetProperty(item => item.NewPlanId, 1L));
        }
        using var factory = new ApiFactory(fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);
        var before = await ExistingStudentsAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 10)
            .Select(index => client.PostAsJsonAsync("/api/Student", Request(a.BranchId, a.RoomId, a.BedId, index))));

        var accepted = responses.Where(response => response.StatusCode == HttpStatusCode.OK).ToList();
        var refused = responses.Where(response => response.StatusCode != HttpStatusCode.OK).ToList();
        Assert.Equal(3, accepted.Count);
        Assert.Equal(7, refused.Count);
        foreach (var response in refused)
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var error = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
            Assert.Contains("limit", error.GetProperty("Message").GetString());
        }
        Assert.Equal(Enumerable.Range(1, 3).Select(number => $"MCH-STU-{number:000000}").Order().ToList(),
            (await CodesAsync(accepted)).Order().ToList());
        await using var verify = fixture.CreateDbContext();
        Assert.Equal(3, (await verify.NumberSeries.SingleAsync(series =>
            series.TenantId == a.TenantId && series.IdentifierType == IdentifierType.Student)).LastNumber);
        Assert.Equal(3, await verify.Students.CountAsync(item => item.FullName.StartsWith(Name)));
        Assert.Equal(3, await verify.AuditLogs.CountAsync(item => item.ModuleName == "Student" && item.ActionName == "Create"));
        Assert.Equal(existing + 3, await verify.Students.CountAsync(item => item.TenantId == a.TenantId && item.IsActive));
        Assert.Equal(before, await ExistingStudentsAsync());
    }

    private async Task StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, fixture.Data.StudentA.BranchId);
        await fixture.ProvisionStudentSeriesAsync(fixture.Data.TenantA.TenantId);
    }

    private async Task<long> AddInactiveBedAsync()
    {
        await using var context = fixture.CreateDbContext();
        var bed = new Bed
        {
            TenantId = fixture.Data.StudentA.TenantId, RoomId = fixture.Data.StudentA.RoomId,
            BedNumber = "Inactive concurrency bed", IsActive = false, CreatedAt = DateTime.UtcNow
        };
        context.Beds.Add(bed);
        await context.SaveChangesAsync();
        return bed.BedId;
    }

    /// <summary>The students that existed before the burst, to prove none of them is touched.</summary>
    private async Task<List<string>> ExistingStudentsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Students.IgnoreQueryFilters().Where(item => !item.FullName.StartsWith(Name))
            .OrderBy(item => item.StudentId)
            .Select(item => $"{item.StudentId}|{item.TenantId}|{item.StudentCode}|{item.BranchId}|{item.RoomId}|{item.BedId}|{item.FullName}|{item.IsActive}")
            .ToListAsync();
    }

    private static async Task<List<string>> CodesAsync(IEnumerable<HttpResponseMessage> responses)
    {
        var codes = new List<string>();
        foreach (var response in responses)
        {
            codes.Add((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("studentCode").GetString()!);
        }
        return codes;
    }

    private static object Request(long branchId, long roomId, long bedId, int index) => new
    {
        BranchId = branchId, RoomId = roomId, BedId = bedId, FullName = $"{Name} {index}",
        MobileNumber = $"9100000{index:000}", Email = $"concurrent{index}@integration.test", Address = "x"
    };
}
