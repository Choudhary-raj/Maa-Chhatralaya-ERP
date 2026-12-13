using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Services;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Enums;
using MaaChhatralaya.Persistence;
using MaaChhatralaya.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class StaffIdentifierIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public StaffIdentifierIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Staff_creation_generates_employee_code_and_uses_current_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;
        await CreateEmployeeSeriesAsync(tenantAId, "MCH");

        await using (var context = _fixture.CreateDbContextForTenant(tenantAId))
        {
            var tenantContext = new TenantContext(tenantAId);
            var service = new StaffService(
                new StaffRepository(context),
                new TestCurrentUserService(tenantAId),
                new BusinessIdentifierGenerator(
                    new NumberSeriesRepository(context, tenantContext)),
                new UnitOfWork(context, tenantContext),
                new BranchRepository(context));

            var staff = new Staff
            {
                TenantId = tenantBId,
                EmployeeCode = "caller-supplied",
                FullName = "Generated Employee"
            };

            await service.CreateAsync(staff);

            Assert.Equal(tenantAId, staff.TenantId);
            Assert.Equal("MCH-EMP-000001", staff.EmployeeCode);
            Assert.NotEqual(default, staff.CreatedAt);

            var nextStaff = new Staff
            {
                FullName = "Second Generated Employee"
            };
            await service.CreateAsync(nextStaff);
            Assert.Equal("MCH-EMP-000002", nextStaff.EmployeeCode);
        }

        await using var tenantAContext =
            _fixture.CreateDbContextForTenant(tenantAId);
        await using var tenantBContext =
            _fixture.CreateDbContextForTenant(tenantBId);
        await using var noTenantContext =
            _fixture.CreateDbContextForTenant(0);

        var savedStaff = await tenantAContext.Staff
            .OrderBy(item => item.Id)
            .ToListAsync();
        Assert.Equal(
            new[] { "MCH-EMP-000001", "MCH-EMP-000002" },
            savedStaff.Select(item => item.EmployeeCode));
        Assert.Empty(await tenantBContext.Staff.ToListAsync());
        Assert.Empty(await noTenantContext.Staff.ToListAsync());
        Assert.All(savedStaff, staff => Assert.Null(staff.BranchId));

        var series = await tenantAContext.NumberSeries.SingleAsync(
            item => item.IdentifierType == IdentifierType.Employee);
        Assert.Equal(2, series.LastNumber);
    }

    [Fact]
    public async Task Employee_code_is_unique_per_tenant_but_may_repeat_across_tenants()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantAId = _fixture.Data.TenantA.TenantId;
        var tenantBId = _fixture.Data.TenantB.TenantId;
        const string employeeCode = "MCH-EMP-000001";

        await AddStaffAsync(tenantAId, employeeCode, "Tenant A Employee");
        await AddStaffAsync(tenantBId, employeeCode, "Tenant B Employee");

        await using (var context = _fixture.CreateDbContextForTenant(tenantAId))
        {
            context.Staff.Add(new Staff
            {
                TenantId = tenantAId,
                EmployeeCode = employeeCode,
                FullName = "Duplicate Tenant A Employee",
                CreatedAt = DateTime.UtcNow
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());
            Assert.Equal(
                PostgresErrorCodes.UniqueViolation,
                Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }
    }

    [Fact]
    public async Task Staff_creation_accepts_a_branch_in_the_current_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        await CreateEmployeeSeriesAsync(tenantId, "MCH");
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var tenantContext = new TenantContext(tenantId);
        var service = new StaffService(
            new StaffRepository(context),
            new TestCurrentUserService(tenantId),
            new BusinessIdentifierGenerator(
                new NumberSeriesRepository(context, tenantContext)),
            new UnitOfWork(context, tenantContext),
            new BranchRepository(context));
        var staff = new Staff
        {
            FullName = "Branch Employee",
            BranchId = _fixture.Data.StudentA.BranchId
        };

        await service.CreateAsync(staff);

        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        var saved = await verify.Staff.SingleAsync();
        Assert.Equal(staff.BranchId, saved.BranchId);
        Assert.Equal(tenantId, saved.TenantId);
        Assert.Equal("MCH-EMP-000001", saved.EmployeeCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Staff_creation_rejects_foreign_or_missing_branch_without_advancing_series(
        bool useForeignBranch)
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        await CreateEmployeeSeriesAsync(tenantId, "MCH");
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        var tenantContext = new TenantContext(tenantId);
        var service = new StaffService(
            new StaffRepository(context),
            new TestCurrentUserService(tenantId),
            new BusinessIdentifierGenerator(
                new NumberSeriesRepository(context, tenantContext)),
            new UnitOfWork(context, tenantContext),
            new BranchRepository(context));
        var staff = new Staff
        {
            FullName = "Invalid Branch Employee",
            BranchId = useForeignBranch
                ? _fixture.Data.StudentB.BranchId
                : long.MaxValue
        };

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => service.CreateAsync(staff));

        Assert.Equal("Branch not found.", exception.Message);
        await using var verify = _fixture.CreateDbContextForTenant(tenantId);
        Assert.Empty(await verify.Staff.ToListAsync());
        Assert.Equal(0, (await verify.NumberSeries.SingleAsync(
            series => series.IdentifierType == IdentifierType.Employee)).LastNumber);
    }

    [Fact]
    public async Task Staff_branch_foreign_key_rejects_cross_tenant_reference()
    {
        await _fixture.ResetAndSeedAsync();
        var tenantId = _fixture.Data.TenantA.TenantId;
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        context.Staff.Add(new Staff
        {
            TenantId = tenantId,
            BranchId = _fixture.Data.StudentB.BranchId,
            EmployeeCode = "MCH-EMP-000001",
            FullName = "Cross Tenant Employee",
            CreatedAt = DateTime.UtcNow
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());

        var inner = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, inner.SqlState);
        Assert.Equal("FK_staff_branches_TenantId_BranchId", inner.ConstraintName);
    }

    private async Task CreateEmployeeSeriesAsync(long tenantId, string prefix)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var repository = new NumberSeriesRepository(
            context,
            new TenantContext(tenantId));
        await repository.CreateSeriesAsync(IdentifierType.Employee, prefix);
        await transaction.CommitAsync();
    }

    private async Task AddStaffAsync(
        long tenantId,
        string employeeCode,
        string fullName)
    {
        await using var context = _fixture.CreateDbContextForTenant(tenantId);
        context.Staff.Add(new Staff
        {
            TenantId = tenantId,
            EmployeeCode = employeeCode,
            FullName = fullName,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private sealed class TenantContext(long tenantId) : ITenantExecutionContext
    {
        public long TenantId => tenantId;
    }

    private sealed class TestCurrentUserService(long tenantId) : ICurrentUserService
    {
        public long UserId => 1;

        public long TenantId => tenantId;

        public long RoleId => 1;

        public long SessionId => 1;

        public string Username => "staff-integration-test";
    }
}
