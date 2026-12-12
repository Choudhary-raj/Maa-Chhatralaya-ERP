using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using MaaChhatralaya.Application.Common.Exceptions;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class NotificationRecipientIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public NotificationRecipientIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Creation_accepts_active_same_tenant_recipient_and_rejects_other_recipients()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var inactive = await context.Users.SingleAsync(
                user => user.UserId == _fixture.Data.Users["student-a"].UserId);
            inactive.IsActive = false;
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["admin-a"]);
        var recipient = _fixture.Data.Users["warden-a"];
        var accepted = await client.PostAsJsonAsync("/api/Notification", new
        {
            UserId = recipient.UserId, Title = "Accepted recipient", Message = "Test"
        });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);

        foreach (var invalidId in new[]
        {
            _fixture.Data.Users["superadmin-b"].UserId,
            _fixture.Data.Users["student-a"].UserId,
            long.MaxValue,
            0L
        })
        {
            var rejected = await client.PostAsJsonAsync("/api/Notification", new
            {
                UserId = invalidId, Title = "Rejected recipient", Message = "Test"
            });
            Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
        }

        await using var verify = _fixture.CreateDbContext();
        var notification = await verify.Notifications.SingleAsync(item => item.Title == "Accepted recipient");
        Assert.Equal(recipient.UserId, notification.UserId);
        Assert.Equal(recipient.TenantId, notification.TenantId);
        Assert.False(await verify.Notifications.AnyAsync(item => item.Title == "Rejected recipient"));
    }

    [Fact]
    public async Task Internal_creation_preserves_valid_explicit_recipient_and_rejects_foreign_recipient()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var previousContext = accessor.HttpContext;
        var actor = _fixture.Data.Users["admin-a"];
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, actor.UserId.ToString()),
                new Claim("tenantId", actor.TenantId.ToString())
            }, "test"))
        };

        try
        {
            var service = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var recipient = _fixture.Data.Users["warden-a"];
            await service.CreateForTenantAdminAsync(new Notification
            {
                UserId = recipient.UserId,
                Title = "Explicit internal recipient",
                Message = "Test"
            });
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.CreateForTenantAdminAsync(new Notification
                {
                    UserId = _fixture.Data.Users["superadmin-b"].UserId,
                    Title = "Foreign internal recipient",
                    Message = "Test"
                }));

            await using var verify = _fixture.CreateDbContext();
            var notification = await verify.Notifications.SingleAsync(
                item => item.Title == "Explicit internal recipient");
            Assert.Equal(recipient.UserId, notification.UserId);
            Assert.False(await verify.Notifications.AnyAsync(
                item => item.Title == "Foreign internal recipient"));
        }
        finally
        {
            accessor.HttpContext = previousContext;
        }
    }

    [Fact]
    public async Task Internal_notifications_select_lowest_active_same_tenant_admin()
    {
        await _fixture.ResetAndSeedAsync();
        var admin = _fixture.Data.Users["admin-a"];
        await using (var context = _fixture.CreateDbContext())
        {
            context.Users.Add(new User
            {
                TenantId = admin.TenantId,
                Username = "second-notification-admin",
                FullName = "Second notification admin",
                PasswordHash = admin.PasswordHash,
                RoleId = admin.RoleId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(_fixture.Data.Users["warden-a"]);
        var response = await client.PostAsJsonAsync("/api/Complaint", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            Title = "Admin recipient test",
            Description = "Test",
            Category = "General"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var verify = _fixture.CreateDbContext();
        var notification = await verify.Notifications.SingleAsync(item => item.Title == "New Complaint");
        Assert.Equal(admin.TenantId, notification.TenantId);
        Assert.Equal(admin.UserId, notification.UserId);
    }

    [Fact]
    public async Task Internal_notifications_fall_back_to_actor_when_no_active_tenant_admin_exists()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var admin = await context.Users.SingleAsync(
                user => user.UserId == _fixture.Data.Users["admin-a"].UserId);
            admin.IsActive = false;
            await context.SaveChangesAsync();
        }

        var actor = _fixture.Data.Users["superadmin-a"];
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var client = await factory.CreateAuthenticatedClientAsync(actor);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Complaint", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            Title = "Actor recipient test",
            Description = "Test",
            Category = "General"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/Visitor/checkin", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            VisitorName = "Test visitor",
            MobileNumber = "9000000099",
            Relation = "Test"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/FeeCollection/pay", new
        {
            StudentId = _fixture.Data.StudentA.StudentId,
            Amount = 50m,
            PaymentMode = "Cash",
            Remarks = "Actor recipient test"
        })).StatusCode);

        await using var verify = _fixture.CreateDbContext();
        var notifications = await verify.Notifications
            .Where(item => item.Title == "New Complaint" ||
                           item.Title == "Visitor Check-In" ||
                           item.Title == "Fee Received")
            .ToListAsync();
        Assert.Equal(3, notifications.Count);
        Assert.All(notifications, notification =>
        {
            Assert.Equal(actor.TenantId, notification.TenantId);
            Assert.Equal(actor.UserId, notification.UserId);
        });
    }

    [Fact]
    public async Task Reminder_worker_rejects_foreign_recipient_without_saving_notification()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var assignments = await context.StudentFeeAssignments
                .IgnoreQueryFilters()
                .ToListAsync();
            var assignmentA = assignments.Single(
                item => item.TenantId == _fixture.Data.TenantA.TenantId);
            assignmentA.DueDate = DateTime.UtcNow.Date.AddDays(-1);
            assignmentA.CreatedByUserId =
                _fixture.Data.Users["superadmin-b"].UserId;
            assignments.Single(
                item => item.TenantId == _fixture.Data.TenantB.TenantId)
                .DueDate = DateTime.UtcNow.Date.AddDays(-1);
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var worker = new FeeDueReminderWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            factory.Services.GetRequiredService<
                ILogger<FeeDueReminderWorker>>());
        Assert.Equal(1, await worker.ProcessTenantsOnceAsync());

        await using var verify = _fixture.CreateDbContext();
        var notifications = await verify.Notifications
            .IgnoreQueryFilters()
            .Where(item => item.Title == "Fee Due Reminder")
            .ToListAsync();
        var notification = Assert.Single(notifications);
        Assert.Equal(_fixture.Data.TenantB.TenantId, notification.TenantId);
        Assert.Equal(_fixture.Data.Users["superadmin-b"].UserId, notification.UserId);

        var storedAssignments = await verify.StudentFeeAssignments
            .IgnoreQueryFilters()
            .ToListAsync();
        Assert.Null(storedAssignments.Single(item =>
            item.TenantId == _fixture.Data.TenantA.TenantId).ReminderSentAt);
        Assert.NotNull(storedAssignments.Single(item =>
            item.TenantId == _fixture.Data.TenantB.TenantId).ReminderSentAt);
    }
}
