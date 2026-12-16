using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Branches;
using MaaChhatralaya.Application.DTOs.Security;
using MaaChhatralaya.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

public sealed class BranchApiTests
{
    [Theory]
    [InlineData("SUPER_ADMIN", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("ADMIN", HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData("WARDEN", HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("ACCOUNTANT", HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData("STUDENT", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Endpoints_enforce_roles_and_delegate_creation(
        string roleCode,
        HttpStatusCode createStatus,
        HttpStatusCode readStatus,
        HttpStatusCode deactivateStatus)
    {
        var service = new StubBranchService();
        using var factory = CreateFactory(service);
        using var client = CreateClient(factory, roleCode);

        var create = await client.PostAsJsonAsync("/api/Branch", new
        {
            HostelId = 7,
            BranchCode = "MAIN",
            BranchName = "Main Branch",
            IsMainBranch = true,
            TenantId = 999
        });

        Assert.Equal(createStatus, create.StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync("/api/Branch")).StatusCode);
        Assert.Equal(readStatus, (await client.GetAsync("/api/Branch/9")).StatusCode);
        Assert.Equal(
            deactivateStatus,
            (await client.PatchAsync("/api/Branch/9/deactivate", null)).StatusCode);
        Assert.Equal(
            deactivateStatus == HttpStatusCode.OK ? 9 : null,
            service.DeactivatedBranchId);
        if (createStatus == HttpStatusCode.OK)
        {
            Assert.NotNull(service.Created);
            Assert.Equal(7, service.Created.HostelId);
            Assert.Equal("MAIN", service.Created.BranchCode);
            Assert.Equal("Main Branch", service.Created.BranchName);
            Assert.Equal(0, service.Created.TenantId);
            Assert.False(service.Created.IsMainBranch);
            var result = await create.Content.ReadFromJsonAsync<ApiResponse<bool>>();
            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.True(result.Data);
        }
        else
        {
            Assert.Null(service.Created);
        }
    }

    [Fact]
    public async Task Anonymous_requests_require_authentication()
    {
        var service = new StubBranchService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/Branch", new CreateBranchRequest
            {
                BranchCode = "MAIN",
                BranchName = "Main Branch"
            })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Branch")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/Branch/9")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PatchAsync("/api/Branch/9/deactivate", null)).StatusCode);
        Assert.Null(service.Created);
        Assert.Null(service.DeactivatedBranchId);
    }

    [Fact]
    public async Task Reads_return_branch_dtos_and_missing_branch_returns_not_found()
    {
        using var factory = CreateFactory(new StubBranchService());
        using var client = CreateClient(factory, "WARDEN");

        var list = await client.GetFromJsonAsync<ApiResponse<List<BranchResponse>>>(
            "/api/Branch");
        Assert.NotNull(list);
        Assert.True(list.Success);
        var listed = Assert.Single(list.Data!);

        var detail = await client.GetFromJsonAsync<ApiResponse<BranchResponse>>(
            "/api/Branch/9");
        Assert.NotNull(detail);
        Assert.True(detail.Success);
        Assert.NotNull(detail.Data);
        Assert.Equal(listed.BranchId, detail.Data.BranchId);
        Assert.Equal(42, detail.Data.TenantId);
        Assert.Equal("MAIN", detail.Data.BranchCode);
        Assert.Equal("Main Branch", detail.Data.BranchName);
        Assert.True(detail.Data.IsActive);
        Assert.True(detail.Data.IsMainBranch);

        var missing = await client.GetAsync("/api/Branch/10");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var failure = await missing.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(failure);
        Assert.False(failure.Success);
        Assert.Equal("Branch not found.", failure.Message);
    }

    [Fact]
    public async Task Swagger_contains_all_three_branch_endpoints()
    {
        using var factory = CreateFactory(new StubBranchService());
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");

        Assert.True(paths.GetProperty("/api/Branch").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/Branch").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/Branch/{id}").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/Branch/{id}/deactivate")
            .TryGetProperty("patch", out _));
    }

    private static WebApplicationFactory<Program> CreateFactory(StubBranchService service)
    {
        return new ApiFactory(
            "Host=127.0.0.1;Port=1;Database=branch_api_no_database;Username=unused")
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IBranchService>();
                services.AddSingleton<IBranchService>(service);
                services.RemoveAll<ISecuritySettingsService>();
                services.AddSingleton<ISecuritySettingsService, StubSessionService>();
            }));
    }

    private static HttpClient CreateClient(
        WebApplicationFactory<Program> factory, string roleCode)
    {
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<IJwtTokenService>()
            .GenerateToken(new User
            {
                UserId = 1,
                TenantId = 42,
                RoleId = 1,
                Username = "branch-api-test",
                Role = new SystemRole { RoleId = 1, RoleCode = roleCode, IsSystemRole = true }
            }, 1);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private sealed class StubBranchService : IBranchService
    {
        public Branch? Created { get; private set; }
        public long? DeactivatedBranchId { get; private set; }

        private readonly Branch _branch = new()
        {
            BranchId = 9,
            TenantId = 42,
            BranchCode = "MAIN",
            BranchName = "Main Branch",
            IsActive = true,
            IsMainBranch = true
        };

        public Task CreateAsync(Branch branch)
        {
            Created = branch;
            return Task.CompletedTask;
        }

        public Task DeactivateAsync(long branchId)
        {
            DeactivatedBranchId = branchId;
            return Task.CompletedTask;
        }

        public Task ReactivateAsync(long branchId) =>
            throw new NotSupportedException();

        public Task<Branch?> GetByIdAsync(long branchId) =>
            Task.FromResult(branchId == _branch.BranchId ? _branch : null);

        public Task<List<Branch>> GetAllAsync() =>
            Task.FromResult(new List<Branch> { _branch });
    }

    private sealed class StubSessionService : ISecuritySettingsService
    {
        public Task<bool> IsCurrentSessionActiveAsync() => Task.FromResult(true);

        public Task<SecurityProfileResponse?> GetProfileAsync() =>
            throw new NotSupportedException();

        public Task<bool> ChangePasswordAsync(string currentPassword, string newPassword) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<UserSessionResponse>> GetActiveSessionsAsync() =>
            throw new NotSupportedException();

        public Task<bool> RevokeSessionAsync(long userSessionId) =>
            throw new NotSupportedException();

        public Task<bool> RevokeAllOtherSessionsAsync() =>
            throw new NotSupportedException();

        public Task<bool> RevokeAllSessionsAsync() =>
            throw new NotSupportedException();
    }
}
