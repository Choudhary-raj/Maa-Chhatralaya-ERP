using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Floors;
using MaaChhatralaya.Application.DTOs.Wings;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

/// <summary>
/// Wing and Floor API (Commit 5): permission-first authorization (one structure.*
/// policy per action, no role gates), tenant isolation, validation, lifecycle rules
/// surfaced as HTTP status codes, idempotent PATCH endpoints and the ApiResponse
/// envelope used by the Branch/Room endpoints. Disposable Testcontainers database only.
/// </summary>
[Collection(PostgresCollection.CollectionName)]
public sealed class WingFloorApiTests
{
    private readonly PostgresFixture _fixture;

    public WingFloorApiTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private long TenantA => _fixture.Data.TenantA.TenantId;

    private long TenantB => _fixture.Data.TenantB.TenantId;

    private long BranchA => _fixture.Data.StudentA.BranchId;

    private long BranchB => _fixture.Data.StudentB.BranchId;

    private sealed record StructureRoute(string Method, string Url, object? Body, string Permission);

    // ------------------------------------------------------------ Wing happy path

    [Fact]
    public async Task Admin_can_run_the_full_wing_lifecycle_with_the_api_envelope()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var createResponse = await client.PostAsJsonAsync("/api/Wing",
            new CreateWingRequest { BranchId = BranchA, WingName = "North Wing", WingCode = " NW " });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadAsync<WingResponse>(createResponse, "Wing created successfully.");
        Assert.True(created.WingId > 0);
        Assert.Equal(TenantA, created.TenantId);
        Assert.Equal(BranchA, created.BranchId);
        Assert.Equal("North Wing", created.WingName);
        Assert.Equal("NW", created.WingCode);
        Assert.True(created.IsActive);
        Assert.NotEqual(default, created.CreatedAt);

        var byId = await ReadAsync<WingResponse>(
            await client.GetAsync($"/api/Wing/{created.WingId}"), "Wing retrieved successfully.");
        Assert.Equal(created.WingId, byId.WingId);
        Assert.Equal("NW", byId.WingCode);

        var list = await ReadAsync<List<WingResponse>>(
            await client.GetAsync($"/api/Wing/branch/{BranchA}"), "Wings retrieved successfully.");
        Assert.Equal(created.WingId, Assert.Single(list).WingId);

        var updated = await ReadAsync<WingResponse>(
            await client.PutAsJsonAsync($"/api/Wing/{created.WingId}",
                new UpdateWingRequest { WingName = "North Block", WingCode = null }),
            "Wing updated successfully.");
        Assert.Equal("North Block", updated.WingName);
        Assert.Null(updated.WingCode);

        var deactivated = await ReadAsync<WingResponse>(
            await client.PatchAsync($"/api/Wing/{created.WingId}/deactivate", null),
            "Wing deactivated successfully.");
        Assert.False(deactivated.IsActive);
        var deactivatedAgain = await ReadAsync<WingResponse>(
            await client.PatchAsync($"/api/Wing/{created.WingId}/deactivate", null),
            "Wing deactivated successfully.");
        Assert.False(deactivatedAgain.IsActive);

        Assert.Empty(await ReadAsync<List<WingResponse>>(
            await client.GetAsync($"/api/Wing/branch/{BranchA}"), "Wings retrieved successfully."));
        Assert.Single(await ReadAsync<List<WingResponse>>(
            await client.GetAsync($"/api/Wing/branch/{BranchA}?includeInactive=true"),
            "Wings retrieved successfully."));

        var reactivated = await ReadAsync<WingResponse>(
            await client.PatchAsync($"/api/Wing/{created.WingId}/reactivate", null),
            "Wing reactivated successfully.");
        Assert.True(reactivated.IsActive);
        var reactivatedAgain = await ReadAsync<WingResponse>(
            await client.PatchAsync($"/api/Wing/{created.WingId}/reactivate", null),
            "Wing reactivated successfully.");
        Assert.True(reactivatedAgain.IsActive);

        // Audit only on state change: the repeated PATCH calls were no-ops.
        await using var context = _fixture.CreateDbContext();
        var audits = await context.AuditLogs.IgnoreQueryFilters()
            .Where(x => x.EntityName == "Wing" && x.EntityId == created.WingId)
            .Select(x => x.ActionName)
            .ToListAsync();
        Assert.Equal(1, audits.Count(x => x == "Create"));
        Assert.Equal(1, audits.Count(x => x == "Update"));
        Assert.Equal(1, audits.Count(x => x == "Deactivate"));
        Assert.Equal(1, audits.Count(x => x == "Reactivate"));
    }

    [Fact]
    public async Task Super_admin_can_create_and_read_wings_and_floors()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);

        var wing = await CreateWingAsync(client, BranchA, "Super Wing");
        var floor = await CreateFloorAsync(client, BranchA, wing.WingId, 1, "First");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Wing/{wing.WingId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Floor/{floor.FloorId}")).StatusCode);
    }

    // ----------------------------------------------------------- Floor happy path

    [Fact]
    public async Task Admin_can_run_the_full_floor_lifecycle_with_and_without_a_wing()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var wing = await CreateWingAsync(client, BranchA, "East Wing");

        var inWingResponse = await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, WingId = wing.WingId, FloorNumber = 1, FloorName = "First" });
        var inWing = await ReadAsync<FloorResponse>(inWingResponse, "Floor created successfully.");
        Assert.Equal(TenantA, inWing.TenantId);
        Assert.Equal(BranchA, inWing.BranchId);
        Assert.Equal(wing.WingId, inWing.WingId);
        Assert.Equal(1, inWing.FloorNumber);
        Assert.Equal("First", inWing.FloorName);
        Assert.True(inWing.IsActive);

        // The same number is allowed directly under the branch (no wing) ...
        var noWing = await CreateFloorAsync(client, BranchA, null, 1, "Ground annex");
        Assert.Null(noWing.WingId);
        // ... and zero/negative numbers are valid floor numbers.
        var basement = await CreateFloorAsync(client, BranchA, null, -1, "Basement");

        var all = await ReadAsync<List<FloorResponse>>(
            await client.GetAsync($"/api/Floor/branch/{BranchA}"), "Floors retrieved successfully.");
        Assert.Equal(
            new[] { inWing.FloorId, noWing.FloorId, basement.FloorId }.OrderBy(x => x),
            all.Select(x => x.FloorId).OrderBy(x => x));

        var ofWing = await ReadAsync<List<FloorResponse>>(
            await client.GetAsync($"/api/Floor/branch/{BranchA}?wingId={wing.WingId}"),
            "Floors retrieved successfully.");
        Assert.Equal(inWing.FloorId, Assert.Single(ofWing).FloorId);

        var withoutWing = await ReadAsync<List<FloorResponse>>(
            await client.GetAsync($"/api/Floor/branch/{BranchA}?withoutWing=true"),
            "Floors retrieved successfully.");
        Assert.Equal(
            new[] { noWing.FloorId, basement.FloorId }.OrderBy(x => x),
            withoutWing.Select(x => x.FloorId).OrderBy(x => x));

        var updated = await ReadAsync<FloorResponse>(
            await client.PutAsJsonAsync($"/api/Floor/{inWing.FloorId}",
                new UpdateFloorRequest { FloorNumber = 2, FloorName = "Second" }),
            "Floor updated successfully.");
        Assert.Equal(2, updated.FloorNumber);
        Assert.Equal("Second", updated.FloorName);
        Assert.Equal(wing.WingId, updated.WingId);

        var deactivated = await ReadAsync<FloorResponse>(
            await client.PatchAsync($"/api/Floor/{inWing.FloorId}/deactivate", null),
            "Floor deactivated successfully.");
        Assert.False(deactivated.IsActive);
        Assert.False((await ReadAsync<FloorResponse>(
            await client.PatchAsync($"/api/Floor/{inWing.FloorId}/deactivate", null),
            "Floor deactivated successfully.")).IsActive);

        Assert.Empty(await ReadAsync<List<FloorResponse>>(
            await client.GetAsync($"/api/Floor/branch/{BranchA}?wingId={wing.WingId}"),
            "Floors retrieved successfully."));
        Assert.Single(await ReadAsync<List<FloorResponse>>(
            await client.GetAsync($"/api/Floor/branch/{BranchA}?wingId={wing.WingId}&includeInactive=true"),
            "Floors retrieved successfully."));

        Assert.True((await ReadAsync<FloorResponse>(
            await client.PatchAsync($"/api/Floor/{inWing.FloorId}/reactivate", null),
            "Floor reactivated successfully.")).IsActive);
        Assert.True((await ReadAsync<FloorResponse>(
            await client.PatchAsync($"/api/Floor/{inWing.FloorId}/reactivate", null),
            "Floor reactivated successfully.")).IsActive);

        await using var context = _fixture.CreateDbContext();
        var audits = await context.AuditLogs.IgnoreQueryFilters()
            .Where(x => x.EntityName == "Floor" && x.EntityId == inWing.FloorId)
            .Select(x => x.ActionName)
            .ToListAsync();
        Assert.Equal(1, audits.Count(x => x == "Deactivate"));
        Assert.Equal(1, audits.Count(x => x == "Reactivate"));
    }

    [Fact]
    public async Task Floor_list_rejects_wingId_combined_with_withoutWing()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var wing = await CreateWingAsync(client, BranchA, "Combo Wing");

        var response = await client.GetAsync(
            $"/api/Floor/branch/{BranchA}?wingId={wing.WingId}&withoutWing=true");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(body);
        Assert.False(body.Success);
    }

    // ------------------------------------------------------------ Authentication

    [Fact]
    public async Task Every_wing_and_floor_endpoint_requires_authentication()
    {
        await ResetAsync();
        var (wingId, floorId) = await SeedWingAndFloorAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var anonymous = factory.CreateClient();

        foreach (var route in Routes(wingId, floorId))
        {
            var response = await SendAsync(anonymous, route);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized,
                $"{route.Method} {route.Url} returned {(int)response.StatusCode}, expected 401.");
        }

        await AssertStructureUnchangedAsync(wingId, floorId);
    }

    // ------------------------------------------------------------- Authorization

    [Theory]
    [InlineData("warden-a")]
    [InlineData("accountant-a")]
    [InlineData("student-a")]
    public async Task Roles_without_structure_grants_are_forbidden_on_every_endpoint(string username)
    {
        await ResetAsync();
        var (wingId, floorId) = await SeedWingAndFloorAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users[username]);

        foreach (var route in Routes(wingId, floorId))
        {
            var response = await SendAsync(client, route);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden,
                $"{username}: {route.Method} {route.Url} returned {(int)response.StatusCode}, expected 403.");
        }

        await AssertStructureUnchangedAsync(wingId, floorId);
    }

    [Fact]
    public async Task Each_endpoint_requires_exactly_its_own_permission_code()
    {
        await ResetAsync();
        var (wingId, floorId) = await SeedWingAndFloorAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);

        // One tenant custom role per code, holding only that code. The assign-floor code
        // (reserved for the later room endpoint) and an empty role must open nothing.
        var holders = PermissionCodes.StructurePermissions.Append("none").ToList();
        for (var index = 0; index < holders.Count; index++)
        {
            var code = holders[index];
            var user = await CreateTenantRoleUserAsync(
                $"S{index}", code == "none" ? Array.Empty<string>() : new[] { code });
            using var client = await factory.CreateAuthenticatedClientAsync(user);

            foreach (var route in Routes(wingId, floorId))
            {
                var response = await SendAsync(client, route);
                if (route.Permission == code)
                {
                    Assert.True(
                        response.StatusCode is not HttpStatusCode.Forbidden and not HttpStatusCode.Unauthorized,
                        $"{code}: {route.Method} {route.Url} returned {(int)response.StatusCode}, expected access.");
                }
                else
                {
                    Assert.True(response.StatusCode == HttpStatusCode.Forbidden,
                        $"{code}: {route.Method} {route.Url} returned {(int)response.StatusCode}, expected 403.");
                }
            }
        }
    }

    [Fact]
    public async Task A_view_only_holder_can_read_but_not_change_the_structure()
    {
        await ResetAsync();
        var (wingId, floorId) = await SeedWingAndFloorAsync();
        var viewer = await CreateTenantRoleUserAsync("VIEW", PermissionCodes.ViewStructure);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(viewer);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Wing/branch/{BranchA}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/Floor/{floorId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/Wing",
            new CreateWingRequest { BranchId = BranchA, WingName = "Viewer Wing" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, FloorNumber = 9, FloorName = "Viewer" })).StatusCode);

        await AssertStructureUnchangedAsync(wingId, floorId);
    }

    [Fact]
    public void Wing_and_floor_actions_carry_exactly_one_permission_policy_and_no_role_gate()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        var expected = new Dictionary<string, string>
        {
            ["Wing.Create"] = PermissionCodes.CreateWing,
            ["Wing.GetByBranch"] = PermissionCodes.ViewStructure,
            ["Wing.GetById"] = PermissionCodes.ViewStructure,
            ["Wing.Update"] = PermissionCodes.UpdateWing,
            ["Wing.Deactivate"] = PermissionCodes.DeactivateWing,
            ["Wing.Reactivate"] = PermissionCodes.ReactivateWing,
            ["Floor.Create"] = PermissionCodes.CreateFloor,
            ["Floor.GetByBranch"] = PermissionCodes.ViewStructure,
            ["Floor.GetById"] = PermissionCodes.ViewStructure,
            ["Floor.Update"] = PermissionCodes.UpdateFloor,
            ["Floor.Deactivate"] = PermissionCodes.DeactivateFloor,
            ["Floor.Reactivate"] = PermissionCodes.ReactivateFloor
        };

        var actions = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Select(endpoint => (endpoint, descriptor: endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()))
            .Where(item => item.descriptor?.ControllerName is "Wing" or "Floor")
            .ToList();

        Assert.Equal(
            expected.Keys.OrderBy(x => x),
            actions.Select(item => $"{item.descriptor!.ControllerName}.{item.descriptor.ActionName}").OrderBy(x => x));

        foreach (var (endpoint, descriptor) in actions)
        {
            var key = $"{descriptor!.ControllerName}.{descriptor.ActionName}";
            var authorize = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
            Assert.All(authorize, item => Assert.True(string.IsNullOrEmpty(item.Roles), $"{key} has a role gate."));
            var policies = authorize.Where(item => item.Policy is not null).Select(item => item.Policy).ToList();
            Assert.Equal(expected[key], Assert.Single(policies));
            Assert.Empty(endpoint.Metadata.GetOrderedMetadata<IAllowAnonymous>());
        }
    }

    // ------------------------------------------------------------ Tenant isolation

    [Fact]
    public async Task Another_tenants_wings_floors_and_branches_are_not_found()
    {
        await ResetAsync();
        var (foreignWingId, foreignFloorId) = await SeedWingAndFloorAsync(TenantB, BranchB);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        foreach (var route in Routes(foreignWingId, foreignFloorId, BranchB))
        {
            var response = await SendAsync(client, route);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound,
                $"{route.Method} {route.Url} returned {(int)response.StatusCode}, expected 404.");
        }

        // A tenant B wing id cannot be used to place a floor in a tenant A branch.
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, WingId = foreignWingId, FloorNumber = 7, FloorName = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/Floor/branch/{BranchA}?wingId={foreignWingId}")).StatusCode);

        await AssertStructureUnchangedAsync(foreignWingId, foreignFloorId, TenantB);
        await using var context = _fixture.CreateDbContext();
        Assert.Equal(1, await context.Wings.IgnoreQueryFilters().CountAsync());
        Assert.Equal(1, await context.Floors.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task Lists_contain_only_the_callers_tenant_data()
    {
        await ResetAsync();
        var (wingA, floorA) = await SeedWingAndFloorAsync(TenantA, BranchA);
        var (wingB, floorB) = await SeedWingAndFloorAsync(TenantB, BranchB);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["superadmin-b"]);

        var wingsA = await ReadAsync<List<WingResponse>>(
            await clientA.GetAsync($"/api/Wing/branch/{BranchA}?includeInactive=true"), "Wings retrieved successfully.");
        var floorsA = await ReadAsync<List<FloorResponse>>(
            await clientA.GetAsync($"/api/Floor/branch/{BranchA}?includeInactive=true"), "Floors retrieved successfully.");
        var wingsB = await ReadAsync<List<WingResponse>>(
            await clientB.GetAsync($"/api/Wing/branch/{BranchB}?includeInactive=true"), "Wings retrieved successfully.");

        Assert.Equal(wingA, Assert.Single(wingsA).WingId);
        Assert.Equal(floorA, Assert.Single(floorsA).FloorId);
        Assert.Equal(wingB, Assert.Single(wingsB).WingId);
        Assert.All(wingsA, x => Assert.Equal(TenantA, x.TenantId));
        Assert.All(floorsA, x => Assert.Equal(TenantA, x.TenantId));
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/Wing/{wingA}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/Floor/{floorA}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientB.GetAsync($"/api/Floor/{floorB}")).StatusCode);
    }

    [Fact]
    public async Task Tenant_id_in_a_request_body_is_ignored()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var response = await client.PostAsJsonAsync("/api/Wing",
            new { TenantId = TenantB, BranchId = BranchA, WingName = "Spoofed Wing" });

        var wing = await ReadAsync<WingResponse>(response, "Wing created successfully.");
        Assert.Equal(TenantA, wing.TenantId);
    }

    [Fact]
    public async Task A_wing_of_another_branch_is_not_found_for_floors()
    {
        await ResetAsync();
        var otherBranch = await SeedBranchAsync(TenantA, "WF-OTHER");
        var (otherWing, _) = await SeedWingAndFloorAsync(TenantA, otherBranch);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var create = await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, WingId = otherWing, FloorNumber = 3, FloorName = "Cross" });
        Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
        Assert.Equal("NOT_FOUND", (await ReadErrorAsync(create)).ErrorCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/Floor/branch/{BranchA}?wingId={otherWing}")).StatusCode);
    }

    // --------------------------------------------------------------- Validation

    [Fact]
    public async Task Invalid_requests_return_400_and_change_nothing()
    {
        await ResetAsync();
        var (wingId, floorId) = await SeedWingAndFloorAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);

        var invalid = new (string Method, string Url, object Body)[]
        {
            ("POST", "/api/Wing", new { BranchId = BranchA, WingName = "" }),
            ("POST", "/api/Wing", new { BranchId = BranchA, WingName = "   " }),
            ("POST", "/api/Wing", new { BranchId = BranchA, WingName = new string('w', 201) }),
            ("POST", "/api/Wing", new { BranchId = BranchA, WingName = "Ok", WingCode = new string('c', 51) }),
            ("POST", "/api/Wing", new { BranchId = 0, WingName = "Ok" }),
            ("PUT", $"/api/Wing/{wingId}", new { WingName = "" }),
            ("PUT", $"/api/Wing/{wingId}", new { WingName = "Ok", WingCode = new string('c', 51) }),
            ("POST", "/api/Floor", new { BranchId = BranchA, FloorName = "No number" }),
            ("POST", "/api/Floor", new { BranchId = BranchA, FloorNumber = 4, FloorName = "" }),
            ("POST", "/api/Floor", new { BranchId = BranchA, FloorNumber = 4, FloorName = new string('f', 101) }),
            ("POST", "/api/Floor", new { BranchId = BranchA, WingId = 0, FloorNumber = 4, FloorName = "Zero wing" }),
            ("POST", "/api/Floor", new { BranchId = 0, FloorNumber = 4, FloorName = "No branch" }),
            ("PUT", $"/api/Floor/{floorId}", new { FloorName = "No number" }),
            ("PUT", $"/api/Floor/{floorId}", new { FloorNumber = 1, FloorName = "" })
        };

        foreach (var (method, url, body) in invalid)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(body) };
            var response = await client.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest,
                $"{method} {url} {JsonSerializer.Serialize(body)} returned {(int)response.StatusCode}, expected 400.");
        }

        await AssertStructureUnchangedAsync(wingId, floorId);

        // Exactly at the limits is accepted (code limit applies after trimming).
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Wing", new CreateWingRequest
        {
            BranchId = BranchA, WingName = new string('w', 200), WingCode = $"  {new string('c', 50)}  "
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Floor", new CreateFloorRequest
        {
            BranchId = BranchA, FloorNumber = 40, FloorName = new string('f', 100)
        })).StatusCode);
    }

    // ---------------------------------------------------------------- Not found

    [Fact]
    public async Task Missing_wings_floors_and_branches_return_404()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        const long missing = long.MaxValue;

        foreach (var route in Routes(missing, missing, missing))
        {
            var response = await SendAsync(client, route);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound,
                $"{route.Method} {route.Url} returned {(int)response.StatusCode}, expected 404.");
            var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            Assert.NotNull(body);
            Assert.False(body.Success);
            Assert.False(string.IsNullOrWhiteSpace(body.Message));
        }

        var getWing = await client.GetAsync($"/api/Wing/{missing}");
        var envelope = await getWing.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Equal("Wing not found.", envelope!.Message);
        var getFloor = await client.GetAsync($"/api/Floor/{missing}");
        Assert.Equal("Floor not found.", (await getFloor.Content.ReadFromJsonAsync<ApiResponse<object>>())!.Message);
    }

    // ------------------------------------------------------------- Rule conflicts

    [Fact]
    public async Task Duplicate_wing_name_and_code_return_409()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var first = await CreateWingAsync(client, BranchA, "North Wing", "NW");
        var second = await CreateWingAsync(client, BranchA, "South Wing", "SW");

        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Wing",
            new CreateWingRequest { BranchId = BranchA, WingName = "  NORTH   wing " }), StructureDuplicates.WingNameMessage);
        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Wing",
            new CreateWingRequest { BranchId = BranchA, WingName = "West Wing", WingCode = "NW" }), StructureDuplicates.WingCodeMessage);
        await AssertConflictAsync(await client.PutAsJsonAsync($"/api/Wing/{second.WingId}",
            new UpdateWingRequest { WingName = "north wing", WingCode = "SW" }), StructureDuplicates.WingNameMessage);

        // An inactive wing still reserves its name (D4).
        Assert.Equal(HttpStatusCode.OK, (await client.PatchAsync($"/api/Wing/{first.WingId}/deactivate", null)).StatusCode);
        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Wing",
            new CreateWingRequest { BranchId = BranchA, WingName = "North Wing" }), StructureDuplicates.WingNameMessage);

        // The same name is fine in another branch.
        var otherBranch = await SeedBranchAsync(TenantA, "WF-DUP");
        await CreateWingAsync(client, otherBranch, "North Wing", "NW");
    }

    [Fact]
    public async Task Duplicate_floor_numbers_return_409_within_the_same_parent()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var wing = await CreateWingAsync(client, BranchA, "Floor Wing");
        await CreateFloorAsync(client, BranchA, wing.WingId, 1, "First");
        var noWing = await CreateFloorAsync(client, BranchA, null, 1, "First direct");
        var other = await CreateFloorAsync(client, BranchA, null, 2, "Second direct");

        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, WingId = wing.WingId, FloorNumber = 1, FloorName = "Dup" }),
            StructureDuplicates.FloorNumberInWingMessage);
        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, FloorNumber = 1, FloorName = "Dup" }),
            StructureDuplicates.FloorNumberWithoutWingMessage);
        await AssertConflictAsync(await client.PutAsJsonAsync($"/api/Floor/{other.FloorId}",
            new UpdateFloorRequest { FloorNumber = noWing.FloorNumber, FloorName = "Second direct" }),
            StructureDuplicates.FloorNumberWithoutWingMessage);
    }

    [Fact]
    public async Task Inactive_parents_block_create_and_reactivate_with_409()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var wing = await CreateWingAsync(client, BranchA, "Parent Wing");
        var floor = await CreateFloorAsync(client, BranchA, wing.WingId, 1, "First");

        // Floor reactivation requires an active wing.
        Assert.Equal(HttpStatusCode.OK, (await client.PatchAsync($"/api/Floor/{floor.FloorId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PatchAsync($"/api/Wing/{wing.WingId}/deactivate", null)).StatusCode);
        await AssertConflictAsync(await client.PatchAsync($"/api/Floor/{floor.FloorId}/reactivate", null), "Wing is inactive.");
        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, WingId = wing.WingId, FloorNumber = 2, FloorName = "Second" }),
            "Wing is inactive.");

        // Wing reactivation and wing/floor creation require an active branch.
        await SetBranchActiveAsync(BranchA, false);
        await AssertConflictAsync(await client.PatchAsync($"/api/Wing/{wing.WingId}/reactivate", null), "Branch is inactive.");
        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Wing",
            new CreateWingRequest { BranchId = BranchA, WingName = "Late Wing" }), "Branch is inactive.");
        await AssertConflictAsync(await client.PostAsJsonAsync("/api/Floor",
            new CreateFloorRequest { BranchId = BranchA, FloorNumber = 5, FloorName = "Late" }), "Branch is inactive.");

        await using var context = _fixture.CreateDbContext();
        Assert.False((await context.Wings.SingleAsync(x => x.WingId == wing.WingId)).IsActive);
        Assert.False((await context.Floors.SingleAsync(x => x.FloorId == floor.FloorId)).IsActive);
        Assert.Equal(1, await context.Wings.CountAsync());
        Assert.Equal(1, await context.Floors.CountAsync());
    }

    [Fact]
    public async Task Deactivation_is_blocked_by_active_children_with_409()
    {
        await ResetAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var wing = await CreateWingAsync(client, BranchA, "Busy Wing");
        var floor = await CreateFloorAsync(client, BranchA, wing.WingId, 1, "Busy floor");
        await SeedRoomAsync(floor.FloorId, "WF-101");

        await AssertConflictAsync(await client.PatchAsync($"/api/Wing/{wing.WingId}/deactivate", null), "active floors");
        await AssertConflictAsync(await client.PatchAsync($"/api/Floor/{floor.FloorId}/deactivate", null), "active rooms");

        await using var context = _fixture.CreateDbContext();
        Assert.True((await context.Wings.SingleAsync(x => x.WingId == wing.WingId)).IsActive);
        Assert.True((await context.Floors.SingleAsync(x => x.FloorId == floor.FloorId)).IsActive);
        Assert.Equal(0, await context.AuditLogs.IgnoreQueryFilters().CountAsync(x => x.ActionName == "Deactivate"));
    }

    // ------------------------------------------------------------------ Swagger

    [Fact]
    public async Task Swagger_lists_the_wing_and_floor_routes()
    {
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        foreach (var resource in new[] { "Wing", "Floor" })
        {
            Assert.True(paths.GetProperty($"/api/{resource}").TryGetProperty("post", out _));
            Assert.True(paths.GetProperty($"/api/{resource}/branch/{{branchId}}").TryGetProperty("get", out _));
            Assert.True(paths.GetProperty($"/api/{resource}/{{id}}").TryGetProperty("get", out _));
            Assert.True(paths.GetProperty($"/api/{resource}/{{id}}").TryGetProperty("put", out _));
            Assert.True(paths.GetProperty($"/api/{resource}/{{id}}/deactivate").TryGetProperty("patch", out _));
            Assert.True(paths.GetProperty($"/api/{resource}/{{id}}/reactivate").TryGetProperty("patch", out _));
        }
    }

    // ------------------------------------------------------------------ Helpers

    /// <summary>The twelve Wing/Floor routes and the permission each one requires.</summary>
    private IEnumerable<StructureRoute> Routes(long wingId, long floorId, long? branchId = null)
    {
        var branch = branchId ?? BranchA;
        return new[]
        {
            new StructureRoute("GET", $"/api/Wing/branch/{branch}", null, PermissionCodes.ViewStructure),
            new StructureRoute("POST", "/api/Wing",
                new CreateWingRequest { BranchId = branch, WingName = $"Route Wing {Guid.NewGuid():N}" },
                PermissionCodes.CreateWing),
            new StructureRoute("GET", $"/api/Wing/{wingId}", null, PermissionCodes.ViewStructure),
            new StructureRoute("PUT", $"/api/Wing/{wingId}",
                new UpdateWingRequest { WingName = "Seed Wing" }, PermissionCodes.UpdateWing),
            new StructureRoute("PATCH", $"/api/Wing/{wingId}/deactivate", null, PermissionCodes.DeactivateWing),
            new StructureRoute("PATCH", $"/api/Wing/{wingId}/reactivate", null, PermissionCodes.ReactivateWing),
            new StructureRoute("GET", $"/api/Floor/branch/{branch}", null, PermissionCodes.ViewStructure),
            new StructureRoute("POST", "/api/Floor",
                new CreateFloorRequest { BranchId = branch, FloorNumber = Random.Shared.Next(100, 100_000), FloorName = "Route floor" },
                PermissionCodes.CreateFloor),
            new StructureRoute("GET", $"/api/Floor/{floorId}", null, PermissionCodes.ViewStructure),
            new StructureRoute("PUT", $"/api/Floor/{floorId}",
                new UpdateFloorRequest { FloorNumber = 1, FloorName = "Seed floor" }, PermissionCodes.UpdateFloor),
            new StructureRoute("PATCH", $"/api/Floor/{floorId}/deactivate", null, PermissionCodes.DeactivateFloor),
            new StructureRoute("PATCH", $"/api/Floor/{floorId}/reactivate", null, PermissionCodes.ReactivateFloor)
        };
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, StructureRoute route)
    {
        var request = new HttpRequestMessage(new HttpMethod(route.Method), route.Url);
        if (route.Body is not null)
        {
            request.Content = JsonContent.Create(route.Body, route.Body.GetType());
        }

        return client.SendAsync(request);
    }

    /// <summary>
    /// Respawn clears the migration-seeded grants, so the default structure grants of
    /// AddStructurePermissions (global grants for SUPER_ADMIN and ADMIN only) are
    /// re-created here for each test.
    /// </summary>
    private async Task ResetAsync()
    {
        await _fixture.ResetAndSeedAsync();
        await using var context = CreateUnscopedContext();
        var roleIds = new[]
        {
            _fixture.Data.Users["superadmin-a"].RoleId,
            _fixture.Data.Users["admin-a"].RoleId
        };
        context.RolePermissionGrants.AddRange(roleIds.SelectMany(roleId =>
            PermissionCodes.StructurePermissions.Select(code => new RolePermissionGrant
            {
                RoleId = roleId,
                PermissionCode = code
            })));
        await context.SaveChangesAsync();
    }

    private HostelDbContext CreateUnscopedContext() =>
        new(new DbContextOptionsBuilder<HostelDbContext>()
            .UseNpgsql(_fixture.ConnectionString)
            .Options);

    private async Task<User> CreateTenantRoleUserAsync(string suffix, params string[] codes)
    {
        await using var context = CreateUnscopedContext();
        var role = new SystemRole
        {
            TenantId = TenantA,
            RoleCode = $"STRUCTURE_{suffix}",
            RoleName = $"Structure {suffix}",
            IsSystemRole = false,
            CreatedAt = DateTime.UtcNow
        };
        context.SystemRoles.Add(role);
        await context.SaveChangesAsync();

        context.RolePermissionGrants.AddRange(codes.Select(code => new RolePermissionGrant
        {
            TenantId = TenantA,
            RoleId = role.RoleId,
            PermissionCode = code
        }));
        var user = new User
        {
            TenantId = TenantA,
            RoleId = role.RoleId,
            Username = $"structure-{suffix.ToLowerInvariant()}",
            FullName = $"Structure {suffix}",
            Email = $"structure-{suffix.ToLowerInvariant()}@integration.test",
            PasswordHash = _fixture.Data.Users["admin-a"].PasswordHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastPasswordChangeUtc = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        user.Role = role;
        return user;
    }

    private async Task<(long WingId, long FloorId)> SeedWingAndFloorAsync(long? tenantId = null, long? branchId = null)
    {
        var tenant = tenantId ?? TenantA;
        var branch = branchId ?? BranchA;
        await using var context = CreateUnscopedContext();
        var wing = new Wing
        {
            TenantId = tenant,
            BranchId = branch,
            WingName = "Seed Wing",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Wings.Add(wing);
        await context.SaveChangesAsync();
        var floor = new Floor
        {
            TenantId = tenant,
            BranchId = branch,
            FloorNumber = 1,
            FloorName = "Seed floor",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Floors.Add(floor);
        await context.SaveChangesAsync();
        return (wing.WingId, floor.FloorId);
    }

    private async Task AssertStructureUnchangedAsync(long wingId, long floorId, long? tenantId = null)
    {
        await using var context = CreateUnscopedContext();
        var wing = await context.Wings.IgnoreQueryFilters().SingleAsync(x => x.WingId == wingId);
        var floor = await context.Floors.IgnoreQueryFilters().SingleAsync(x => x.FloorId == floorId);
        Assert.Equal(tenantId ?? TenantA, wing.TenantId);
        Assert.Equal("Seed Wing", wing.WingName);
        Assert.True(wing.IsActive);
        Assert.Equal("Seed floor", floor.FloorName);
        Assert.Equal(1, floor.FloorNumber);
        Assert.True(floor.IsActive);
        Assert.Equal(1, await context.Wings.IgnoreQueryFilters().CountAsync(x => x.BranchId == wing.BranchId));
        Assert.Equal(1, await context.Floors.IgnoreQueryFilters().CountAsync(x => x.BranchId == floor.BranchId));
    }

    private async Task<long> SeedBranchAsync(long tenantId, string code)
    {
        await using var context = CreateUnscopedContext();
        var branch = new Branch
        {
            TenantId = tenantId,
            BranchCode = code,
            BranchName = $"Branch {code}",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }

    private async Task SetBranchActiveAsync(long branchId, bool isActive)
    {
        await using var context = CreateUnscopedContext();
        await context.Branches.IgnoreQueryFilters()
            .Where(x => x.BranchId == branchId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, isActive));
    }

    private async Task SeedRoomAsync(long floorId, string number)
    {
        await using var context = CreateUnscopedContext();
        context.Rooms.Add(new Room
        {
            TenantId = TenantA,
            BranchId = BranchA,
            FloorId = floorId,
            RoomNumber = number,
            Capacity = 2,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private async Task<WingResponse> CreateWingAsync(HttpClient client, long branchId, string name, string? code = null) =>
        await ReadAsync<WingResponse>(
            await client.PostAsJsonAsync("/api/Wing",
                new CreateWingRequest { BranchId = branchId, WingName = name, WingCode = code }),
            "Wing created successfully.");

    private async Task<FloorResponse> CreateFloorAsync(
        HttpClient client, long branchId, long? wingId, int number, string name) =>
        await ReadAsync<FloorResponse>(
            await client.PostAsJsonAsync("/api/Floor",
                new CreateFloorRequest { BranchId = branchId, WingId = wingId, FloorNumber = number, FloorName = name }),
            "Floor created successfully.");

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, string message)
    {
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK,
            $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri} returned {(int)response.StatusCode}: {raw}");
        var body = JsonSerializer.Deserialize<ApiResponse<T>>(raw, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(body);
        Assert.True(body.Success);
        Assert.Equal(message, body.Message);
        Assert.NotNull(body.Data);
        return body.Data!;
    }

    private static async Task<ErrorResponse> ReadErrorAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(body);
        Assert.False(body.Success);
        return body;
    }

    private static async Task AssertConflictAsync(HttpResponseMessage response, string expectedMessagePart)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await ReadErrorAsync(response);
        Assert.Equal("BUSINESS_RULE", body.ErrorCode);
        Assert.Contains(expectedMessagePart, body.Message);
    }
}
