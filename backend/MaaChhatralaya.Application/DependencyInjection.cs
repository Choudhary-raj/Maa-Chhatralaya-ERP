using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;

namespace MaaChhatralaya.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IHostelCalendar, HostelCalendar>();
        services.AddScoped<IBusinessIdentifierGenerator, BusinessIdentifierGenerator>();
        services.AddScoped<IFeeBalanceService, FeeBalanceService>();
        services.AddScoped<IAssignmentOwnershipService, AssignmentOwnershipService>();
        services.AddScoped<IBalanceTransferService, BalanceTransferService>();
        services.AddScoped<IRbacAdministrationService, RbacAdministrationService>();
        services.AddScoped<IPrimaryAdminService, PrimaryAdminService>();
        services.AddScoped<
            IEmployeeNumberSeriesProvisioningService,
            EmployeeNumberSeriesProvisioningService>();
        services.AddScoped<IStudentIdentifierSettingsService, StudentIdentifierSettingsService>();
        services.AddScoped<IStaffService, StaffService>();
        services.AddScoped<IStudentTransferService, StudentTransferService>();

        services.AddScoped<
            ITenantService,
            TenantService>();

        services.AddScoped<
            IUserService,
            UserService>();

        services.AddScoped<
            IBranchService,
            BranchService>();

        services.AddScoped<
            IRoomService,
            RoomService>();

        services.AddScoped<
            IHostelService,
            HostelService>();

        services.AddScoped<
            IWingService,
            WingService>();

        services.AddScoped<
            IFloorService,
            FloorService>();

        services.AddScoped<
            IJwtTokenService,
            JwtTokenService>();

        services.AddScoped<
            IRefreshTokenService,
            RefreshTokenService>();

        services.AddScoped<
            IPasswordResetService,
            PasswordResetService>();

        services.AddScoped<
            ISecuritySettingsService,
            SecuritySettingsService>();

        services.AddScoped<
            ISubscriptionService,
            SubscriptionService>();

        services.AddScoped<
            IBedService,
            BedService>();

        services.AddScoped<
            IStudentService,
            StudentService>();

        services.AddScoped<
            IStudentListService,
            StudentListService>();

        services.AddScoped<
            IBedAllocationService,
            BedAllocationService>();

        services.AddScoped<
            IFeeTransactionService,
            FeeTransactionService>();

        services.AddScoped<
            IDashboardService,
            DashboardService>();

        services.AddScoped<
            IFeeStructureService,
            FeeStructureService>();

        services.AddScoped<
            IFinanceService,
            FinanceService>();

        services.AddScoped<
            IRoleService,
            RoleService>();

        services.AddScoped<
            IAttendanceService,
            AttendanceService>();
        services.AddScoped<IAttendanceCorrectionService, AttendanceCorrectionService>();
        services.AddScoped<IAccessScopeService, AccessScopeService>();

        services.AddScoped<
            IVisitorService,
            VisitorService>();

        services.AddScoped<
            IComplaintService,
            ComplaintService>();

        services.AddScoped<
            IInventoryService,
            InventoryService>();

        services.AddScoped<
            IAuditLogService,
            AuditLogService>();
        services.AddScoped<
            INotificationService,
            NotificationService>();

        services.AddScoped<
            IReportService,
            ReportService>();
services.AddScoped<
    IRecoveryCaseService,
    RecoveryCaseService>();

services.AddScoped<
    IFeeAssignmentService,
    FeeAssignmentService>();

services.AddScoped<
    IPromiseToPayReminderService,
    PromiseToPayReminderService>();


services.AddScoped<
    IFeeDueReminderService,
    FeeDueReminderService>();

        return services;
    }
}