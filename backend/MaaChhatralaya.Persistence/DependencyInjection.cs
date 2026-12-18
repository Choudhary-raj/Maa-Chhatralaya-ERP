using MaaChhatralaya.Application.Contracts;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

using MaaChhatralaya.Domain.Interfaces;

using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;

namespace MaaChhatralaya.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isProduction)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection must be configured.");
        }

        var postgresConnection = new NpgsqlConnectionStringBuilder(connectionString);
        if (isProduction && postgresConnection.SslMode != SslMode.VerifyFull)
        {
            throw new InvalidOperationException(
                "Production PostgreSQL connections must set SSL Mode=VerifyFull.");
        }

        services.AddDbContext<HostelDbContext>((provider, options) =>
        {
            provider.GetRequiredService<ILogger<HostelDbContext>>()
                .LogInformation(
                    "Database target: Host={Host} Port={Port} Database={Database} Username={Username} PasswordLength={PasswordLength}",
                    postgresConnection.Host,
                    postgresConnection.Port,
                    postgresConnection.Database,
                    postgresConnection.Username,
                    postgresConnection.Password?.Length);

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<
            ITenantRepository,
            TenantRepository>();

        services.AddScoped<INumberSeriesRepository, NumberSeriesRepository>();
        services.AddScoped<IFeeBalanceRepository, FeeBalanceRepository>();
        services.AddScoped<IAssignmentOwnershipRepository, AssignmentOwnershipRepository>();
        services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
        services.AddScoped<IRbacAdministrationRepository, RbacAdministrationRepository>();
        services.AddScoped<IBalanceTransferRepository, BalanceTransferRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<IUserAccessScopeRepository, UserAccessScopeRepository>();

        services.AddScoped<
            IUserRepository,
            UserRepository>();

        services.AddScoped<
            IRefreshTokenRepository,
            RefreshTokenRepository>();

        services.AddScoped<
            IPasswordResetRepository,
            PasswordResetRepository>();

        services.AddScoped<
            ISubscriptionRepository,
            SubscriptionRepository>();

        services.AddScoped<
            IUnitOfWork,
            UnitOfWork>();

        services.AddScoped<
            IBranchRepository,
            BranchRepository>();

        services.AddScoped<
            IRoomRepository,
            RoomRepository>();

        services.AddScoped<
            IBedRepository,
            BedRepository>();

        services.AddScoped<
            IStudentRepository,
            StudentRepository>();

            services.AddScoped<
            IBedAllocationRepository,
            BedAllocationRepository>();

        services.AddScoped<
            IFeeTransactionRepository,
            FeeTransactionRepository>();

        services.AddScoped<
            IDashboardRepository,
            DashboardRepository>();

        services.AddScoped<
            IFeeStructureRepository,
            FeeStructureRepository>();

        services.AddScoped<
            IFinanceRepository,
            FinanceRepository>();

        services.AddScoped<
            IRoleRepository,
            RoleRepository>();

        services.AddScoped<
            IHostelRepository,
            HostelRepository>();

        services.AddScoped<
            IWingRepository,
            WingRepository>();

        services.AddScoped<
            IFloorRepository,
            FloorRepository>();

        services.AddScoped<
            IAttendanceRepository,
            AttendanceRepository>();

        services.AddScoped<
            IVisitorRepository,
            VisitorRepository>();

        services.AddScoped<
            IComplaintRepository,
            ComplaintRepository>();

        services.AddScoped<
            IInventoryRepository,
            InventoryRepository>();

        services.AddScoped<
            IAuditLogRepository,
            AuditLogRepository>(); 

        services.AddScoped<
            INotificationRepository,
            NotificationRepository>();

        services.AddScoped<
            IReportRepository,
            ReportRepository>();

        services.AddScoped<
            IStudentFeeAssignmentRepository,
            StudentFeeAssignmentRepository>();

services.AddScoped<
    IRecoveryCaseRepository,
    RecoveryCaseRepository>();

        return services;
}
}