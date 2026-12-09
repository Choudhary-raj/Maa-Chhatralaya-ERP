using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using MaaChhatralaya.Domain.Interfaces;

using MaaChhatralaya.Persistence.Contexts;
using MaaChhatralaya.Persistence.Repositories;

namespace MaaChhatralaya.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services)
    {
        services.AddDbContext<HostelDbContext>(options =>
            options.UseNpgsql(
                "Host=localhost;Port=5432;Database=MaaChhatralayaDb;Username=postgres;Password=postgres"));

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