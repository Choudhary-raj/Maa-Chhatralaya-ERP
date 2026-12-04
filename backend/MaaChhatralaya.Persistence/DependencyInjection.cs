using Microsoft.Extensions.DependencyInjection;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Repositories;

namespace MaaChhatralaya.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services)
    {
        services.AddScoped<ITenantRepository, TenantRepository>();

        services.AddScoped<IUserRepository, UserRepository>();

        return services;
    }
}
