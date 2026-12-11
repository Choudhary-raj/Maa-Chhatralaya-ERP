using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

        services.AddDbContext<HostelDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<
            ITenantRepository,
            TenantRepository>();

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
            IHostelService,
            HostelService>();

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