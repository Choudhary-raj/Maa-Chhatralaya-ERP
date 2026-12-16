using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.Application.DTOs.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class SubscriptionIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public SubscriptionIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Existing_tenants_remain_unassigned_and_unrestricted()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var currentResponse =
            await client.GetAsync("/api/subscriptions/current");
        var limitsResponse =
            await client.GetAsync("/api/subscriptions/limits");
        var usageResponse = await client.GetAsync(
            $"/api/subscriptions/tenants/{_fixture.Data.TenantA.TenantId}/usage");

        Assert.Equal(HttpStatusCode.OK, currentResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, limitsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, usageResponse.StatusCode);

        using var currentJson =
            JsonDocument.Parse(await currentResponse.Content.ReadAsStringAsync());
        var current = currentJson.RootElement;
        Assert.Equal(
            "Unassigned",
            current.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, current.GetProperty("plan").ValueKind);

        using var limitsJson =
            JsonDocument.Parse(await limitsResponse.Content.ReadAsStringAsync());
        Assert.False(
            limitsJson.RootElement.GetProperty("quotaEnforced").GetBoolean());

        using var usageJson =
            JsonDocument.Parse(await usageResponse.Content.ReadAsStringAsync());
        Assert.Equal(
            5,
            usageJson.RootElement.GetProperty("activeUsers").GetInt32());
        Assert.False(
            usageJson.RootElement.GetProperty("quotaEnforced").GetBoolean());

        var createUserResponse = await client.PostAsJsonAsync(
            "/api/User",
            new
            {
                tenantId = _fixture.Data.TenantA.TenantId,
                username = "unassigned-extra-user",
                password = "StrongPassword123!",
                fullName = "Unassigned Extra User",
                email = "extra-user@integration.test",
                phone = "9000000099",
                roleId = _fixture.Data.Users["student-a"].RoleId
            });

        Assert.Equal(HttpStatusCode.OK, createUserResponse.StatusCode);

        await using var context = _fixture.CreateDbContext();
        Assert.Equal(
            6,
            await context.Users.CountAsync(user =>
                user.TenantId == _fixture.Data.TenantA.TenantId &&
                user.IsActive));
    }

    [Fact]
    public async Task New_tenant_receives_starter_trial_without_enforcing_quota()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var createResponse = await client.PostAsJsonAsync(
            "/api/Tenant",
            new
            {
                tenantCode = "NEW-TRIAL",
                organizationName = "New Trial Tenant",
                businessMode = "Hostel",
                flatModeEnabled = false
            });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var createdJson =
            JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var tenantId = createdJson.RootElement
            .GetProperty("tenantId")
            .GetInt64();
        Assert.Equal(
            "Trial",
            createdJson.RootElement
                .GetProperty("subscriptionStatus")
                .GetString());
        Assert.Equal(
            30,
            createdJson.RootElement
                .GetProperty("trialDurationDays")
                .GetInt32());

        var subscriptionResponse = await client.GetAsync(
            $"/api/subscriptions/tenants/{tenantId}");
        Assert.Equal(HttpStatusCode.OK, subscriptionResponse.StatusCode);
        using var subscriptionJson =
            JsonDocument.Parse(
                await subscriptionResponse.Content.ReadAsStringAsync());
        var subscription = subscriptionJson.RootElement;
        Assert.Equal("Trial", subscription.GetProperty("status").GetString());
        Assert.Equal(
            "STARTER",
            subscription.GetProperty("plan")
                .GetProperty("code")
                .GetString());
        Assert.Equal(
            30,
            subscription.GetProperty("trialDurationDays").GetInt32());

        var limitsResponse = await client.GetAsync(
            $"/api/subscriptions/tenants/{tenantId}/limits");
        Assert.Equal(HttpStatusCode.OK, limitsResponse.StatusCode);
        using var limitsJson =
            JsonDocument.Parse(await limitsResponse.Content.ReadAsStringAsync());
        Assert.False(
            limitsJson.RootElement.GetProperty("quotaEnforced").GetBoolean());
    }

    [Fact]
    public async Task Assigning_a_plan_enables_quotas_for_an_existing_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var assignment = await client.PostAsJsonAsync(
            $"/api/subscriptions/tenants/{_fixture.Data.TenantA.TenantId}/plan",
            new
            {
                planId = 1,
                reason = "Usage reviewed and Starter is appropriate."
            });
        Assert.Equal(HttpStatusCode.NoContent, assignment.StatusCode);

        var limitsResponse =
            await client.GetAsync(
                $"/api/subscriptions/tenants/{_fixture.Data.TenantA.TenantId}/limits");
        Assert.Equal(HttpStatusCode.OK, limitsResponse.StatusCode);
        using var limitsJson =
            JsonDocument.Parse(await limitsResponse.Content.ReadAsStringAsync());
        var limits = limitsJson.RootElement;
        Assert.Equal("Active", limits.GetProperty("status").GetString());
        Assert.True(limits.GetProperty("quotaEnforced").GetBoolean());

        var overQuotaUserResponse = await client.PostAsJsonAsync(
            "/api/User",
            new
            {
                tenantId = _fixture.Data.TenantA.TenantId,
                username = "over-quota-user",
                password = "StrongPassword123!",
                fullName = "Over Quota User",
                email = "over-quota@integration.test",
                phone = "9000000098",
                roleId = _fixture.Data.Users["student-a"].RoleId
            });

        Assert.Equal(HttpStatusCode.Conflict, overQuotaUserResponse.StatusCode);
    }

    [Fact]
    public async Task Auto_created_main_branch_is_exempt_from_branch_quota()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client =
            await factory.CreateAuthenticatedClientAsync(
                _fixture.Data.Users["superadmin-a"]);

        var assignment = await client.PostAsJsonAsync(
            $"/api/subscriptions/tenants/{_fixture.Data.TenantA.TenantId}/plan",
            new
            {
                planId = 1,
                reason = "Verify Main Branch quota treatment."
            });
        Assert.Equal(HttpStatusCode.NoContent, assignment.StatusCode);

        using var created = await client.PostAsJsonAsync(
            "/api/Hostel",
            new
            {
                TenantId = _fixture.Data.TenantA.TenantId,
                HostelName = "Quota Main Branch Hostel",
                HostelCode = "QUOTA-MAIN",
                Address = "Test address"
            });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        var usageResponse = await client.GetAsync(
            $"/api/subscriptions/tenants/{_fixture.Data.TenantA.TenantId}/usage");
        Assert.Equal(HttpStatusCode.OK, usageResponse.StatusCode);
        var usage = await usageResponse.Content
            .ReadFromJsonAsync<SubscriptionUsageResponse>();
        Assert.NotNull(usage);
        Assert.Equal(1, usage.Branches);
        Assert.Equal(0, usage.RemainingBranches);

        await using var context = _fixture.CreateDbContext();
        var hostelId = await context.Hostels
            .Where(hostel => hostel.HostelCode == "QUOTA-MAIN")
            .Select(hostel => hostel.HostelId)
            .SingleAsync();
        using var additionalBranch = await client.PostAsJsonAsync(
            "/api/Branch",
            new
            {
                HostelId = hostelId,
                BranchCode = "EXTRA",
                BranchName = "Additional Branch"
            });
        Assert.Equal(HttpStatusCode.Conflict, additionalBranch.StatusCode);
    }
}
