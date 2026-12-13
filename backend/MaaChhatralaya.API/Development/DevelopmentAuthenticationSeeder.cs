using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.Security;
using MaaChhatralaya.Application.Validators;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Domain.Interfaces;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MaaChhatralaya.API.Development;

public static class DevelopmentAuthenticationSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("DevelopmentSeed:Enabled"))
        {
            return;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Authentication seeding is only permitted in Development.");
        }

        var connection = new NpgsqlConnectionStringBuilder(
            configuration.GetConnectionString("DefaultConnection"));
        if (connection.Host != "127.0.0.1" ||
            connection.Port != 5433 ||
            connection.Database != "maa_chhatralaya_ef_development")
        {
            throw new InvalidOperationException(
                "Authentication seeding requires the isolated EF-aligned Development database.");
        }

        var password = configuration["DevelopmentSeed:Password"];
        if (password is null || !PasswordPolicyValidator.IsValid(password))
        {
            throw new InvalidOperationException(
                "DevelopmentSeed:Password must be supplied through local secret configuration and satisfy the password policy.");
        }

        var resetPassword = configuration.GetValue<bool>("DevelopmentSeed:ResetPassword");
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<HostelDbContext>();
        var existingUser = await dbContext.Users
            .Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.Username == "dev-admin");
        var tenant = await dbContext.Tenants
            .SingleOrDefaultAsync(tenant => tenant.TenantCode == "DEV_AUTH");

        if (existingUser is not null)
        {
            if (tenant is null ||
                !tenant.IsActive ||
                existingUser.TenantId != tenant.TenantId ||
                !existingUser.IsActive ||
                existingUser.Role?.RoleCode != "SUPER_ADMIN" ||
                existingUser.Role.TenantId is not null)
            {
                throw new InvalidOperationException(
                    "The existing Development account does not match the seed; no account will be changed.");
            }

            if (resetPassword && !PasswordHasher.Verify(password, existingUser.PasswordHash))
            {
                var changed = await scope.ServiceProvider.GetRequiredService<IUserRepository>()
                    .ChangePasswordAsync(
                        existingUser.UserId,
                        existingUser.TenantId,
                        existingUser.PasswordHash,
                        PasswordHasher.Hash(password),
                        DateTime.UtcNow);
                if (!changed)
                {
                    throw new InvalidOperationException(
                        "The Development password reset could not be completed; the account may have changed concurrently.");
                }

                await scope.ServiceProvider.GetRequiredService<IAuditLogService>()
                    .LogForUserAsync(
                        existingUser.UserId,
                        existingUser.TenantId,
                        "Security",
                        "DevelopmentPasswordReset",
                        "User",
                        existingUser.UserId,
                        "Development password reset; refresh tokens, reset tokens and active sessions were revoked.");
            }

            return;
        }

        if (resetPassword)
        {
            throw new InvalidOperationException(
                "Development password reset requires the existing Development account; no account will be created.");
        }

        if (tenant is null)
        {
            tenant = new Tenant
            {
                TenantCode = "DEV_AUTH",
                OrganizationName = "Development Authentication",
                BusinessMode = "Hostel"
            };
            await scope.ServiceProvider.GetRequiredService<ITenantService>()
                .CreateAsync(tenant);
        }
        else if (!tenant.IsActive)
        {
            throw new InvalidOperationException(
                "The Development seed tenant is inactive; no tenant will be changed.");
        }

        var role = await dbContext.SystemRoles.SingleOrDefaultAsync(
            role => role.RoleCode == "SUPER_ADMIN" && role.TenantId == null);
        if (role is null)
        {
            role = new SystemRole
            {
                RoleCode = "SUPER_ADMIN",
                RoleName = "Super Admin",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.SystemRoles.Add(role);
            await dbContext.SaveChangesAsync();
        }

        await scope.ServiceProvider.GetRequiredService<IUserService>()
            .CreateAsync(new User
            {
                TenantId = tenant.TenantId,
                RoleId = role.RoleId,
                Username = "dev-admin",
                FullName = "Development Admin",
                PasswordHash = password,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

        scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(DevelopmentAuthenticationSeeder))
            .LogInformation("Development authentication seed completed.");
    }
}
