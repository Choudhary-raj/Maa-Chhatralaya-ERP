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

        return services;
    }
}