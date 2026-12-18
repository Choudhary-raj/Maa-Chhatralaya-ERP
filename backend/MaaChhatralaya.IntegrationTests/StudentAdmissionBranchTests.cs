using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// A new admission needs a Branch of the caller's tenant that is active and linked to an active
/// Hostel. Existing students are never touched, and no Branch-to-Hostel link is ever inferred.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class StudentAdmissionBranchTests(PostgresFixture fixture)
{
    private const string Name = "Branch rule student";

    [Fact]
    public async Task An_active_branch_of_an_active_hostel_admits_the_student()
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        var hostelId = await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, own.BranchId);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Student", Request(own.BranchId, own.RoomId, fixture.Data.AvailableBedA.BedId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = fixture.CreateDbContext();
        var student = await context.Students.SingleAsync(item => item.FullName == Name);
        Assert.Equal(own.BranchId, student.BranchId);
        Assert.Equal(fixture.Data.TenantA.TenantId, student.TenantId);
        Assert.Equal(hostelId, (await context.Branches.SingleAsync(item => item.BranchId == own.BranchId)).HostelId);
    }

    [Theory]
    [InlineData("hostel-inactive")]
    [InlineData("branch-inactive")]
    [InlineData("branch-without-hostel")]
    public async Task An_invalid_branch_is_refused_without_side_effects(string state)
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        var tenantId = fixture.Data.TenantA.TenantId;
        switch (state)
        {
            case "hostel-inactive":
                await fixture.LinkBranchToHostelAsync(tenantId, own.BranchId, hostelActive: false);
                break;
            case "branch-inactive":
                await fixture.LinkBranchToHostelAsync(tenantId, own.BranchId);
                await using (var context = fixture.CreateDbContext())
                {
                    await context.Branches.Where(item => item.BranchId == own.BranchId)
                        .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsActive, false));
                }
                break;
        }
        var before = await StudentsAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Student", Request(own.BranchId, own.RoomId, fixture.Data.AvailableBedA.BedId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BUSINESS_RULE", error.GetProperty("ErrorCode").GetString());
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.Students.AnyAsync(item => item.FullName == Name));
        Assert.Equal(0, (await verify.NumberSeries.SingleAsync(series => series.IdentifierType == IdentifierType.Student)).LastNumber);
        Assert.False(await verify.AuditLogs.AnyAsync(item => item.ModuleName == "Student" && item.ActionName == "Create"));
        Assert.Equal(before, await StudentsAsync());
    }

    [Fact]
    public async Task A_branch_of_another_tenant_stays_not_found_even_when_it_is_valid_there()
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        var foreign = fixture.Data.StudentB;
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, own.BranchId);
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantB.TenantId, foreign.BranchId);
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Student", Request(foreign.BranchId, own.RoomId, fixture.Data.AvailableBedA.BedId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var verify = fixture.CreateDbContext();
        Assert.False(await verify.Students.AnyAsync(item => item.FullName == Name));
    }

    [Fact]
    public async Task Existing_students_of_a_branch_that_is_no_longer_valid_are_preserved_and_not_relinked()
    {
        using var factory = await StartAsync();
        var own = fixture.Data.StudentA;
        await fixture.LinkBranchToHostelAsync(fixture.Data.TenantA.TenantId, own.BranchId, hostelActive: false);
        var before = await StudentsAsync();
        using var client = await factory.CreateAuthenticatedClientAsync(fixture.Data.Users["admin-a"]);

        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/Student",
            Request(own.BranchId, own.RoomId, fixture.Data.AvailableBedA.BedId))).StatusCode);

        // The existing student stays readable, unchanged, and keeps the branch it already had.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Student/{own.StudentId}")).StatusCode);
        Assert.Equal(before, await StudentsAsync());
        await using var verify = fixture.CreateDbContext();
        var branch = await verify.Branches.SingleAsync(item => item.BranchId == own.BranchId);
        Assert.NotNull(branch.HostelId);
        // The unlinked branch of the other tenant was not given a hostel by anything here.
        Assert.Null((await verify.Branches.IgnoreQueryFilters().SingleAsync(item => item.BranchId == fixture.Data.StudentB.BranchId)).HostelId);
    }

    private async Task<ApiFactory> StartAsync()
    {
        await fixture.ResetAndSeedAsync();
        await fixture.ProvisionStudentSeriesAsync(fixture.Data.TenantA.TenantId);
        return new ApiFactory(fixture.ConnectionString);
    }

    private async Task<List<string>> StudentsAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.Students.IgnoreQueryFilters().OrderBy(item => item.StudentId)
            .Select(item => $"{item.StudentId}|{item.TenantId}|{item.BranchId}|{item.RoomId}|{item.BedId}|{item.StudentCode}|{item.IsActive}")
            .ToListAsync();
    }

    private static object Request(long branchId, long roomId, long bedId) =>
        new
        {
            BranchId = branchId, RoomId = roomId, BedId = bedId, FullName = Name,
            MobileNumber = "9000000011", Email = "branch-rule@integration.test", Address = "Integration test address"
        };
}
