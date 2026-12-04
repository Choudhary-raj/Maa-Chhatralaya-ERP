using Microsoft.Extensions.DependencyInjection;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Services;

namespace MaaChhatralaya.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<ITenantService, TenantService>();

        services.AddScoped<IUserService, UserService>();

        return services;
    }
}