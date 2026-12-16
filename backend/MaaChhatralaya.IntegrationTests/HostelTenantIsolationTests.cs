using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class HostelTenantIsolationTests
{
    private readonly PostgresFixture _fixture;

    public HostelTenantIsolationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Hostel_reads_are_scoped_to_the_current_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var (hostelA, hostelB) = await SeedHostelsAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var hostelsA = await clientA.GetFromJsonAsync<List<Hostel>>("/api/Hostel");
        var hostelsB = await clientB.GetFromJsonAsync<List<Hostel>>("/api/Hostel");

        Assert.Equal(hostelA, Assert.Single(hostelsA!).HostelId);
        Assert.Equal(hostelB, Assert.Single(hostelsB!).HostelId);
        Assert.Equal(HttpStatusCode.OK,
            (await clientA.GetAsync($"/api/Hostel/{hostelA}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.GetAsync($"/api/Hostel/{hostelB}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.GetAsync($"/api/Hostel/{long.MaxValue}")).StatusCode);
    }

    [Fact]
    public async Task Hostel_updates_and_deactivation_cannot_cross_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var (hostelA, hostelB) = await SeedHostelsAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["admin-a"]);
        var update = new
        {
            HostelName = "Updated hostel",
            HostelCode = "UPDATED",
            Address = "Updated address"
        };

        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/api/Hostel/{hostelB}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/api/Hostel/{long.MaxValue}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Hostel/{hostelB}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/Hostel/{long.MaxValue}/deactivate", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/Hostel/{hostelA}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync($"/api/Hostel/{hostelA}/deactivate", null)).StatusCode);

        await using var context = _fixture.CreateDbContext();
        var own = await context.Hostels.SingleAsync(hostel => hostel.HostelId == hostelA);
        var foreign = await context.Hostels
            .IgnoreQueryFilters()
            .SingleAsync(hostel => hostel.HostelId == hostelB);
        Assert.Equal("Updated hostel", own.HostelName);
        Assert.Equal("UPDATED", own.HostelCode);
        Assert.Equal("Updated address", own.Address);
        Assert.False(own.IsActive);
        Assert.Equal("Tenant B hostel", foreign.HostelName);
        Assert.Equal("B", foreign.HostelCode);
        Assert.Equal("Tenant B address", foreign.Address);
        Assert.True(foreign.IsActive);
    }

    [Fact]
    public async Task Super_admin_can_create_a_hostel_for_another_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var clientA = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        using var clientB = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-b"]);

        var response = await clientA.PostAsJsonAsync("/api/Hostel", new
        {
            TenantId = _fixture.Data.TenantB.TenantId,
            HostelName = "Platform created hostel",
            HostelCode = "PLATFORM",
            Address = "Tenant B address"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var context = _fixture.CreateDbContext();
        var created = await context.Hostels
            .IgnoreQueryFilters()
            .SingleAsync(
            hostel => hostel.HostelCode == "PLATFORM");
        Assert.Equal(_fixture.Data.TenantB.TenantId, created.TenantId);
        var mainBranch = Assert.Single(await context.Branches
            .IgnoreQueryFilters()
            .Where(branch => branch.HostelId == created.HostelId)
            .ToListAsync());
        Assert.Equal(created.TenantId, mainBranch.TenantId);
        Assert.Equal("PLATFORM-MAIN", mainBranch.BranchCode);
        Assert.Equal("Main Branch", mainBranch.BranchName);
        Assert.True(mainBranch.IsMainBranch);
        Assert.True(mainBranch.IsActive);
        Assert.Equal(HttpStatusCode.NotFound,
            (await clientA.GetAsync($"/api/Hostel/{created.HostelId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await clientB.GetAsync($"/api/Hostel/{created.HostelId}")).StatusCode);
    }

    [Fact]
    public async Task Main_branch_code_uses_hostel_code_and_respects_length_limit()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);
        var maxLengthCode = new string('H', Hostel.MaxHostelCodeLength);

        using var created = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Maximum Hostel Code",
            maxLengthCode);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var hostel = await context.Hostels
            .SingleAsync(item => item.HostelName == "Maximum Hostel Code");
        var mainBranch = await context.Branches
            .SingleAsync(branch => branch.HostelId == hostel.HostelId);
        Assert.Equal($"{maxLengthCode}-MAIN", mainBranch.BranchCode);
        Assert.Equal(50, mainBranch.BranchCode.Length);

        var tooLongCode = new string('T', Hostel.MaxHostelCodeLength + 1);
        using var invalidCreate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Overlength Hostel Code",
            tooLongCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);

        using var invalidUpdate = await client.PutAsJsonAsync(
            $"/api/Hostel/{hostel.HostelId}",
            new
            {
                HostelName = hostel.HostelName,
                HostelCode = tooLongCode,
                Address = hostel.Address
            });
        Assert.Equal(HttpStatusCode.BadRequest, invalidUpdate.StatusCode);
    }

    [Fact]
    public async Task Hostel_creation_rolls_back_when_main_branch_creation_fails()
    {
        await _fixture.ResetAndSeedAsync();
        await ExecuteSqlAsync(
            _fixture.ConnectionString,
            """
            CREATE FUNCTION public.fail_main_branch_for_phase_3b_test()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $test$
            BEGIN
                IF NEW."IsMainBranch" THEN
                    RAISE EXCEPTION 'Injected Main Branch insert failure';
                END IF;
                RETURN NEW;
            END;
            $test$;

            CREATE TRIGGER TR_fail_main_branch_for_phase_3b_test
                BEFORE INSERT ON public.branches
                FOR EACH ROW
                EXECUTE FUNCTION public.fail_main_branch_for_phase_3b_test();
            """);

        try
        {
            using var factory = new ApiFactory(_fixture.ConnectionString);
            using var client = await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);
            var response = await CreateHostelAsync(
                client,
                _fixture.Data.TenantA.TenantId,
                "Atomic Main Branch Hostel");

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            await using var context = _fixture.CreateDbContext();
            Assert.False(await context.Hostels.IgnoreQueryFilters()
                .AnyAsync(hostel =>
                    hostel.HostelName == "Atomic Main Branch Hostel"));
        }
        finally
        {
            await ExecuteSqlAsync(
                _fixture.ConnectionString,
                """
                DROP TRIGGER IF EXISTS TR_fail_main_branch_for_phase_3b_test
                    ON public.branches;
                DROP FUNCTION IF EXISTS public.fail_main_branch_for_phase_3b_test();
                """);
        }
    }

    [Fact]
    public async Task Main_branch_provisioning_creates_once_and_preserves_existing_branches()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelWithoutMainBranchAsync(
            tenantId,
            "Provisioning Hostel",
            "PROVISION");
        long existingBranchId;

        await using (var context = _fixture.CreateDbContextForTenant(tenantId))
        {
            var branch = new Branch
            {
                TenantId = tenantId,
                HostelId = hostelId,
                BranchCode = "KEEP-CODE",
                BranchName = "Existing Branch",
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            };
            context.Branches.Add(branch);
            await context.SaveChangesAsync();
            existingBranchId = branch.BranchId;
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        Assert.True(await ProvisionMainBranchAsync(factory, tenantId, hostelId));
        Assert.False(await ProvisionMainBranchAsync(factory, tenantId, hostelId));

        await using var result = _fixture.CreateDbContextForTenant(tenantId);
        var branches = await result.Branches
            .Where(branch => branch.HostelId == hostelId)
            .OrderBy(branch => branch.BranchId)
            .ToListAsync();
        var mainBranch = Assert.Single(
            branches,
            branch => branch.IsMainBranch);
        var existingBranch = branches.Single(branch =>
            branch.BranchId == existingBranchId);

        Assert.Equal(2, branches.Count);
        Assert.Equal("PROVISION-MAIN", mainBranch.BranchCode);
        Assert.Equal("Main Branch", mainBranch.BranchName);
        Assert.True(mainBranch.IsActive);
        Assert.Equal("KEEP-CODE", existingBranch.BranchCode);
        Assert.Equal("Existing Branch", existingBranch.BranchName);
        Assert.False(existingBranch.IsActive);
    }

    [Fact]
    public async Task Main_branch_provisioning_creates_an_inactive_branch_for_an_inactive_hostel()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelWithoutMainBranchAsync(
            tenantId,
            "Inactive Provisioning Hostel",
            "INACTIVE-PROVISION",
            isActive: false);
        using var factory = new ApiFactory(_fixture.ConnectionString);

        Assert.True(await ProvisionMainBranchAsync(factory, tenantId, hostelId));
        Assert.False(await ProvisionMainBranchAsync(factory, tenantId, hostelId));

        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var mainBranch = await context.Branches
            .SingleAsync(branch =>
                branch.HostelId == hostelId &&
                branch.IsMainBranch);

        Assert.Equal("INACTIVE-PROVISION-MAIN", mainBranch.BranchCode);
        Assert.False(mainBranch.IsActive);
    }

    [Fact]
    public async Task Main_branch_provisioning_does_not_reactivate_an_existing_main_branch()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelWithoutMainBranchAsync(
            tenantId,
            "Existing Main Branch Hostel",
            "EXISTING-MAIN");

        await using (var context = _fixture.CreateDbContextForTenant(tenantId))
        {
            context.Branches.Add(new Branch
            {
                TenantId = tenantId,
                HostelId = hostelId,
                BranchCode = "LEGACY-MAIN",
                BranchName = "Renamed Main",
                IsMainBranch = true,
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        Assert.False(await ProvisionMainBranchAsync(factory, tenantId, hostelId));

        await using var result = _fixture.CreateDbContextForTenant(tenantId);
        var mainBranch = await result.Branches
            .SingleAsync(branch =>
                branch.HostelId == hostelId &&
                branch.IsMainBranch);
        Assert.Equal("LEGACY-MAIN", mainBranch.BranchCode);
        Assert.Equal("Renamed Main", mainBranch.BranchName);
        Assert.False(mainBranch.IsActive);
    }

    [Fact]
    public async Task Main_branch_provisioning_is_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        var foreignHostelId = await AddHostelWithoutMainBranchAsync(
            _fixture.Data.TenantB.TenantId,
            "Tenant B Provisioning Hostel",
            "TENANT-B-PROVISION");
        using var factory = new ApiFactory(_fixture.ConnectionString);

        await Assert.ThrowsAsync<NotFoundException>(
            () => ProvisionMainBranchAsync(
                factory,
                _fixture.Data.TenantA.TenantId,
                foreignHostelId));

        await using var context = _fixture.CreateDbContext();
        Assert.False(await context.Branches
            .IgnoreQueryFilters()
            .AnyAsync(branch =>
                branch.HostelId == foreignHostelId &&
                branch.IsMainBranch));
    }

    [Fact]
    public async Task Main_branch_provisioning_rolls_back_when_branch_insert_fails()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        var hostelId = await AddHostelWithoutMainBranchAsync(
            tenantId,
            "Failed Provisioning Hostel",
            "FAILED-PROVISION");
        await ExecuteSqlAsync(
            _fixture.ConnectionString,
            """
            CREATE FUNCTION public.fail_main_branch_for_provisioning_test()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $test$
            BEGIN
                IF NEW."IsMainBranch" THEN
                    RAISE EXCEPTION 'Injected Main Branch insert failure';
                END IF;
                RETURN NEW;
            END;
            $test$;

            CREATE TRIGGER TR_fail_main_branch_for_provisioning_test
                BEFORE INSERT ON public.branches
                FOR EACH ROW
                EXECUTE FUNCTION public.fail_main_branch_for_provisioning_test();
            """);

        try
        {
            using var factory = new ApiFactory(_fixture.ConnectionString);
            await Assert.ThrowsAsync<DbUpdateException>(
                () => ProvisionMainBranchAsync(factory, tenantId, hostelId));
        }
        finally
        {
            await ExecuteSqlAsync(
                _fixture.ConnectionString,
                """
                DROP TRIGGER IF EXISTS TR_fail_main_branch_for_provisioning_test
                    ON public.branches;
                DROP FUNCTION IF EXISTS public.fail_main_branch_for_provisioning_test();
                """);
        }

        await using var result = _fixture.CreateDbContextForTenant(tenantId);
        Assert.False(await result.Branches
            .AnyAsync(branch =>
                branch.HostelId == hostelId &&
                branch.IsMainBranch));
    }

    [Fact]
    public async Task Hostel_repository_rejects_foreign_tenant_writes()
    {
        await _fixture.ResetAndSeedAsync();
        var (_, hostelB) = await SeedHostelsAsync();
        await using var context = _fixture.CreateDbContext();
        var repository = new HostelRepository(context);
        var foreign = await context.Hostels
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(
            hostel => hostel.HostelId == hostelB);
        foreign.HostelName = "Attempted cross-tenant update";

        Assert.False(await repository.UpdateAsync(
            foreign, _fixture.Data.TenantA.TenantId));
        Assert.False(await repository.DeactivateAsync(
            hostelB, _fixture.Data.TenantA.TenantId));

        var stored = await context.Hostels
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(
            hostel => hostel.HostelId == hostelB);
        Assert.Equal("Tenant B hostel", stored.HostelName);
        Assert.True(stored.IsActive);
    }

    [Fact]
    public async Task Hostel_create_rejects_duplicate_name_within_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var first = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Central Hostel");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var duplicate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Central Hostel");
        await AssertBusinessRuleConflictAsync(duplicate);
    }

    [Fact]
    public async Task Hostel_create_rejects_duplicate_code_within_tenant_but_allows_another_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var first = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "First Code Hostel",
            "SHARED-CODE");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var duplicate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Duplicate Code Hostel",
            "SHARED-CODE");
        await AssertBusinessRuleConflictAsync(duplicate);

        using var otherTenant = await CreateHostelAsync(
            client,
            _fixture.Data.TenantB.TenantId,
            "Other Tenant Code Hostel",
            "SHARED-CODE");
        Assert.Equal(HttpStatusCode.OK, otherTenant.StatusCode);
    }

    [Fact]
    public async Task Inactive_hostel_reserves_its_code()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var created = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Inactive Code Hostel",
            "INACTIVE-CODE");
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var hostelId = await context.Hostels
            .Where(hostel => hostel.HostelName == "Inactive Code Hostel")
            .Select(hostel => hostel.HostelId)
            .SingleAsync();
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync(
                $"/api/Hostel/{hostelId}/deactivate",
                null)).StatusCode);

        using var duplicate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Replacement Code Hostel",
            "INACTIVE-CODE");
        await AssertBusinessRuleConflictAsync(duplicate);
    }

    [Fact]
    public async Task Hostel_update_rejects_duplicate_code_and_excludes_current_hostel()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var first = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "First Update Code Hostel",
            "FIRST-CODE");
        using var second = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Second Update Code Hostel",
            "SECOND-CODE");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var firstId = await context.Hostels
            .Where(hostel => hostel.HostelName == "First Update Code Hostel")
            .Select(hostel => hostel.HostelId)
            .SingleAsync();

        using var unchangedCode = await client.PutAsJsonAsync(
            $"/api/Hostel/{firstId}",
            new
            {
                HostelName = "First Update Code Hostel",
                HostelCode = "FIRST-CODE",
                Address = "Updated address"
            });
        Assert.Equal(HttpStatusCode.OK, unchangedCode.StatusCode);

        using var duplicate = await client.PutAsJsonAsync(
            $"/api/Hostel/{firstId}",
            new
            {
                HostelName = "First Update Code Hostel",
                HostelCode = "SECOND-CODE",
                Address = "Updated address"
            });
        await AssertBusinessRuleConflictAsync(duplicate);
    }

    [Fact]
    public async Task Hostel_code_unique_index_is_tenant_scoped_and_includes_inactive_hostels()
    {
        await _fixture.ResetAndSeedAsync();
        var code = $"DB-UNIQUE-{Guid.NewGuid():N}";
        await using var context = _fixture.CreateDbContext();

        var inactiveHostel = NewHostel(
            _fixture.Data.TenantA.TenantId,
            "Inactive database-unique hostel");
        inactiveHostel.HostelCode = code;
        inactiveHostel.IsActive = false;

        var otherTenantHostel = NewHostel(
            _fixture.Data.TenantB.TenantId,
            "Other tenant database-unique hostel");
        otherTenantHostel.HostelCode = code;

        context.Hostels.AddRange(inactiveHostel, otherTenantHostel);
        await context.SaveChangesAsync();

        var duplicate = NewHostel(
            _fixture.Data.TenantA.TenantId,
            "Duplicate database-unique hostel");
        duplicate.HostelCode = code;
        context.Hostels.Add(duplicate);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal(
            "UX_Hostels_TenantId_HostelCode",
            postgres.ConstraintName);
    }

    [Fact]
    public async Task Hostel_create_allows_same_name_for_different_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var tenantAResponse = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Shared Hostel");
        using var tenantBResponse = await CreateHostelAsync(
            client,
            _fixture.Data.TenantB.TenantId,
            " shared   hostel ");

        Assert.Equal(HttpStatusCode.OK, tenantAResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tenantBResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.Equal(2, await context.Hostels
            .IgnoreQueryFilters()
            .CountAsync(hostel =>
                hostel.TenantId == _fixture.Data.TenantA.TenantId ||
                hostel.TenantId == _fixture.Data.TenantB.TenantId));
    }

    [Fact]
    public async Task Hostel_create_rejects_case_only_duplicate()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var first = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Maa Chhatralaya");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var duplicate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "maa chhatralaya");
        await AssertBusinessRuleConflictAsync(duplicate);
    }

    [Fact]
    public async Task Hostel_create_rejects_repeated_whitespace_duplicate()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var first = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "North Hostel");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        using var duplicate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            " \tNorth\u00a0  Hostel\u2003 ");
        await AssertBusinessRuleConflictAsync(duplicate);
    }

    [Fact]
    public async Task Inactive_hostel_reserves_its_name()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var created = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "Reserved Hostel");
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var hostelId = await context.Hostels
            .Where(hostel => hostel.HostelName == "Reserved Hostel")
            .Select(hostel => hostel.HostelId)
            .SingleAsync();
        Assert.Equal(HttpStatusCode.OK,
            (await client.PatchAsync(
                $"/api/Hostel/{hostelId}/deactivate",
                null)).StatusCode);

        using var duplicate = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "reserved hostel");
        await AssertBusinessRuleConflictAsync(duplicate);
    }

    [Fact]
    public async Task Hostel_update_rejects_collision_and_excludes_current_hostel()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(
            _fixture.Data.Users["superadmin-a"]);

        using var first = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "North House");
        using var second = await CreateHostelAsync(
            client,
            _fixture.Data.TenantA.TenantId,
            "South House");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        await using var context = _fixture.CreateDbContext();
        var firstId = await context.Hostels
            .Where(hostel => hostel.HostelName == "North House")
            .Select(hostel => hostel.HostelId)
            .SingleAsync();

        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync($"/api/Hostel/{firstId}", new
            {
                HostelName = "  NORTH   HOUSE ",
                HostelCode = "NORTH-UPDATED",
                Address = "Updated address"
            })).StatusCode);

        using var collision = await client.PutAsJsonAsync(
            $"/api/Hostel/{firstId}",
            new
            {
                HostelName = "South House",
                HostelCode = "NORTH-UPDATED",
                Address = "Updated address"
            });
        await AssertBusinessRuleConflictAsync(collision);

        var stored = await context.Hostels
            .SingleAsync(hostel => hostel.HostelId == firstId);
        Assert.Equal("  NORTH   HOUSE ", stored.HostelName);
    }

    [Fact]
    public async Task Hostel_database_index_rejects_normalized_duplicate_names()
    {
        await _fixture.ResetAndSeedAsync();
        await using var context = _fixture.CreateDbContext();
        context.Hostels.Add(
            NewHostel(_fixture.Data.TenantA.TenantId, "Database Hostel"));
        await context.SaveChangesAsync();

        context.Hostels.Add(
            NewHostel(_fixture.Data.TenantA.TenantId, " database   hostel "));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
        var postgresException =
            Assert.IsType<PostgresException>(exception.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgresException.SqlState);
        Assert.Equal(
            "UX_Hostels_TenantId_NormalizedHostelName",
            postgresException.ConstraintName);

        await using var duplicateContext = _fixture.CreateDbContext();
        var repository = new HostelRepository(duplicateContext);
        var conflict = await Assert.ThrowsAsync<
            MaaChhatralaya.Application.Common.Exceptions.BusinessRuleException>(
            () => repository.AddAsync(
                NewHostel(
                    _fixture.Data.TenantA.TenantId,
                    "DATABASE HOSTEL")));
        Assert.Contains("already exists", conflict.Message);
    }

    [Theory]
    [InlineData("  Maa   Chhatralaya  ", "maa chhatralaya")]
    [InlineData("\tMaa\u00a0Chhatralaya\u2003", "maa chhatralaya")]
    public void Hostel_name_normalizer_trims_collapses_and_ignores_case(
        string value,
        string expected)
    {
        Assert.Equal(expected, HostelNameNormalizer.Normalize(value));
    }

    private async Task<(long TenantA, long TenantB)> SeedHostelsAsync()
    {
        await using var context = _fixture.CreateDbContext();
        var hostelA = new Hostel
        {
            TenantId = _fixture.Data.TenantA.TenantId,
            HostelName = "Tenant A hostel",
            HostelCode = "A",
            Address = "Tenant A address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var hostelB = new Hostel
        {
            TenantId = _fixture.Data.TenantB.TenantId,
            HostelName = "Tenant B hostel",
            HostelCode = "B",
            Address = "Tenant B address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Hostels.AddRange(hostelA, hostelB);
        await context.SaveChangesAsync();
        return (hostelA.HostelId, hostelB.HostelId);
    }

    private async Task<long> AddHostelWithoutMainBranchAsync(
        long tenantId,
        string name,
        string hostelCode,
        bool isActive = true)
    {
        await using var context =
            _fixture.CreateDbContextForTenant(tenantId);
        var hostel = NewHostel(tenantId, name);
        hostel.HostelCode = hostelCode;
        hostel.IsActive = isActive;
        context.Hostels.Add(hostel);
        await context.SaveChangesAsync();
        return hostel.HostelId;
    }

    private static async Task<bool> ProvisionMainBranchAsync(
        ApiFactory factory,
        long tenantId,
        long hostelId)
    {
        var accessor = factory.Services
            .GetRequiredService<IHttpContextAccessor>();
        var originalContext = accessor.HttpContext;
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[]
                {
                    new Claim("tenantId", tenantId.ToString())
                },
                "IntegrationTest"))
        };

        try
        {
            await using var scope =
                factory.Services.CreateAsyncScope();
            var service = scope.ServiceProvider
                .GetRequiredService<IHostelService>();
            return await service.ProvisionMissingMainBranchAsync(hostelId);
        }
        finally
        {
            accessor.HttpContext = originalContext;
        }
    }

    private static Task<HttpResponseMessage> CreateHostelAsync(
        HttpClient client,
        long tenantId,
        string name,
        string? hostelCode = null) =>
        client.PostAsJsonAsync("/api/Hostel", new
        {
            TenantId = tenantId,
            HostelName = name,
            HostelCode = hostelCode ?? $"TEST-{Guid.NewGuid():N}",
            Address = "Test address"
        });

    private static async Task AssertBusinessRuleConflictAsync(
        HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var error = document.RootElement;
        Assert.False(error.GetProperty("Success").GetBoolean());
        Assert.Equal(
            "BUSINESS_RULE",
            error.GetProperty("ErrorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            error.GetProperty("TraceId").GetString()));
    }

    private static Hostel NewHostel(
        long tenantId,
        string name) =>
        new()
        {
            TenantId = tenantId,
            HostelName = name,
            HostelCode = $"TEST-{Guid.NewGuid():N}",
            Address = "Test address",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

    private static async Task ExecuteSqlAsync(
        string connectionString,
        string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
