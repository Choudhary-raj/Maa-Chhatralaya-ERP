using System.Net;
using System.Net.Http.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.DTOs.Reports;
using MaaChhatralaya.Application.DTOs.Rooms;
using MaaChhatralaya.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class RoomFloorAssignmentTests
{
    private readonly PostgresFixture _fixture;

    public RoomFloorAssignmentTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Assignment_requires_permission_and_an_active_same_tenant_branch_floor()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        var roomId = _fixture.Data.StudentA.RoomId;
        var activeFloor = await AddFloorAsync(tenantId, branchId, "Active", 1);
        var inactiveFloor = await AddFloorAsync(tenantId, branchId, "Inactive", 2, isActive: false);
        var otherBranchId = await AddBranchAsync(tenantId);
        var otherBranchFloor = await AddFloorAsync(tenantId, otherBranchId, "Other branch", 1);
        var foreignFloor = await AddFloorAsync(
            _fixture.Data.TenantB.TenantId,
            _fixture.Data.StudentB.BranchId,
            "Foreign tenant",
            1);

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["warden-a"]);

        var denied = await client.PatchAsJsonAsync(
            $"/api/Room/{roomId}/floor",
            new { floorId = activeFloor.FloorId });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        await GrantAssignmentPermissionAsync(_fixture.Data.Users["warden-a"]);

        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(client, roomId, activeFloor.FloorId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(client, roomId, activeFloor.FloorId)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(client, roomId, null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await AssignAsync(client, roomId, inactiveFloor.FloorId)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await AssignAsync(client, roomId, foreignFloor.FloorId)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await AssignAsync(client, roomId, otherBranchFloor.FloorId)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await AssignAsync(client, long.MaxValue, activeFloor.FloorId)).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        Assert.Null((await verify.Rooms.SingleAsync(room => room.RoomId == roomId)).FloorId);
        Assert.Equal(
            2,
            await verify.AuditLogs.CountAsync(audit =>
                audit.EntityName == "Room" &&
                audit.EntityId == roomId &&
                audit.ActionName == "AssignFloor"));
    }

    [Fact]
    public async Task Room_reads_include_structure_and_branch_listing_filters_by_floor_and_wing()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var branchId = _fixture.Data.StudentA.BranchId;
        var first = await AddFloorAsync(tenantId, branchId, "North", 1);
        var second = await AddFloorAsync(tenantId, branchId, "South", 1);
        long secondRoomId;
        await using (var context = _fixture.CreateDbContext())
        {
            var room = new Room
            {
                TenantId = tenantId,
                BranchId = branchId,
                RoomNumber = "SECOND-ROOM",
                Capacity = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Rooms.Add(room);
            await context.SaveChangesAsync();
            secondRoomId = room.RoomId;
        }

        var admin = _fixture.Data.Users["superadmin-a"];
        await GrantAssignmentPermissionAsync(admin);
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(admin);

        var unassignedRoom = await ReadAsync<RoomResponse>(
            await client.GetAsync($"/api/Room/{_fixture.Data.StudentA.RoomId}"));
        Assert.Null(unassignedRoom.FloorId);
        Assert.Null(unassignedRoom.FloorName);
        Assert.Null(unassignedRoom.WingId);
        Assert.Null(unassignedRoom.WingName);

        Assert.Equal(
            HttpStatusCode.OK,
            (await AssignAsync(client, _fixture.Data.StudentA.RoomId, first.FloorId)).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await AssignAsync(client, secondRoomId, second.FloorId)).StatusCode);

        var roomRead = await client.GetAsync($"/api/Room/{_fixture.Data.StudentA.RoomId}");
        var roomResponse = await ReadAsync<RoomResponse>(roomRead);
        Assert.Equal(first.FloorId, roomResponse.FloorId);
        Assert.Equal(first.FloorName, roomResponse.FloorName);
        Assert.Equal(first.WingId, roomResponse.WingId);
        Assert.Equal(first.WingName, roomResponse.WingName);

        var byFloor = await ReadAsync<List<RoomResponse>>(
            await client.GetAsync($"/api/Room/branch/{branchId}?floorId={first.FloorId}"));
        Assert.Equal(_fixture.Data.StudentA.RoomId, Assert.Single(byFloor).RoomId);

        var byWing = await ReadAsync<List<RoomResponse>>(
            await client.GetAsync($"/api/Room/branch/{branchId}?wingId={second.WingId}"));
        Assert.Equal(secondRoomId, Assert.Single(byWing).RoomId);

        var unassigned = await ReadAsync<List<RoomResponse>>(
            await client.GetAsync($"/api/Room/branch/{branchId}?floorId={long.MaxValue}"));
        Assert.Empty(unassigned);
    }

    [Fact]
    public async Task Student_report_populates_wing_and_floor_names_after_room_assignment()
    {
        await _fixture.ResetAndSeedAsync();
        var structure = await AddFloorAsync(
            _fixture.Data.TenantA.TenantId,
            _fixture.Data.StudentA.BranchId,
            "Report wing",
            1);
        var admin = _fixture.Data.Users["superadmin-a"];
        await GrantAssignmentPermissionAsync(admin);

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var tenantA = await factory.CreateAuthenticatedClientAsync(admin);
        using var tenantB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var unassigned = await tenantA.GetFromJsonAsync<List<StudentReportDto>>(
            "/api/Report/students");
        Assert.NotNull(unassigned);
        Assert.Equal(string.Empty, Assert.Single(unassigned).FloorName);
        Assert.Equal(string.Empty, unassigned[0].WingName);

        Assert.Equal(
            HttpStatusCode.OK,
            (await AssignAsync(
                tenantA,
                _fixture.Data.StudentA.RoomId,
                structure.FloorId)).StatusCode);

        var assigned = await tenantA.GetFromJsonAsync<List<StudentReportDto>>(
            "/api/Report/students");
        Assert.NotNull(assigned);
        Assert.Equal(structure.FloorName, Assert.Single(assigned).FloorName);
        Assert.Equal(structure.WingName, assigned[0].WingName);

        var foreignTenantReport = await tenantB.GetFromJsonAsync<List<StudentReportDto>>(
            "/api/Report/students");
        Assert.NotNull(foreignTenantReport);
        Assert.Equal(string.Empty, Assert.Single(foreignTenantReport).FloorName);
        Assert.Equal(string.Empty, foreignTenantReport[0].WingName);
    }

    private async Task<(long WingId, long FloorId, string WingName, string FloorName)> AddFloorAsync(
        long tenantId,
        long branchId,
        string name,
        int floorNumber,
        bool isActive = true)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var wing = new Wing
        {
            TenantId = tenantId,
            BranchId = branchId,
            WingName = name,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Wings.Add(wing);
        await context.SaveChangesAsync();

        var floor = new Floor
        {
            TenantId = tenantId,
            BranchId = branchId,
            WingId = wing.WingId,
            FloorNumber = floorNumber,
            FloorName = $"Floor {floorNumber}",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
        context.Floors.Add(floor);
        await context.SaveChangesAsync();

        return (wing.WingId, floor.FloorId, wing.WingName, floor.FloorName);
    }

    private async Task<long> AddBranchAsync(long tenantId)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var branch = new Branch
        {
            TenantId = tenantId,
            BranchCode = $"FLOOR-{Guid.NewGuid():N}",
            BranchName = "Other branch",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Branches.Add(branch);
        await context.SaveChangesAsync();
        return branch.BranchId;
    }

    private async Task GrantAssignmentPermissionAsync(User user)
    {
        await using var context = _fixture.CreateDbContextForTenant(user.TenantId);
        context.RolePermissionGrants.Add(new RolePermissionGrant
        {
            RoleId = user.RoleId,
            PermissionCode = PermissionCodes.AssignRoomFloor
        });
        await context.SaveChangesAsync();
    }

    private static Task<HttpResponseMessage> AssignAsync(
        HttpClient client,
        long roomId,
        long? floorId) =>
        client.PatchAsJsonAsync(
            $"/api/Room/{roomId}/floor",
            new { floorId });

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected 200 but received {(int)response.StatusCode}: {content}");
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        return result.Data;
    }
}
