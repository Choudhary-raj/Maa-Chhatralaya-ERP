using System.Data.Common;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Domain.Entities;
using MaaChhatralaya.Infrastructure.Services;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MaaChhatralaya.IntegrationTests;

[Collection(PostgresCollection.CollectionName)]
public sealed class ReminderServiceIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public ReminderServiceIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Fee_due_reminders_cover_all_tenants_once()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var assignments = await context.StudentFeeAssignments
                .IgnoreQueryFilters()
                .ToListAsync();
            foreach (var assignment in assignments)
            {
                assignment.DueDate = DateTime.UtcNow.Date.AddDays(-30);
                assignment.ReminderSentAt = null;
            }

            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var worker = new FeeDueReminderWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            factory.Services.GetRequiredService<
                ILogger<FeeDueReminderWorker>>());
        var processed = await worker.ProcessTenantsOnceAsync();

        Assert.Equal(2, processed);
        await using (var verification = _fixture.CreateDbContext())
        {
            var notifications = await verification.Notifications
                .IgnoreQueryFilters()
                .Where(notification => notification.Title == "Fee Due Reminder")
                .ToListAsync();
            Assert.Equal(2, notifications.Count);
            Assert.Contains(notifications, notification =>
                notification.TenantId == _fixture.Data.TenantA.TenantId &&
                notification.UserId == _fixture.Data.Users["superadmin-a"].UserId);
            Assert.Contains(notifications, notification =>
                notification.TenantId == _fixture.Data.TenantB.TenantId &&
                notification.UserId == _fixture.Data.Users["superadmin-b"].UserId);
            Assert.All(
                await verification.StudentFeeAssignments
                    .IgnoreQueryFilters()
                    .ToListAsync(),
                assignment => Assert.NotNull(assignment.ReminderSentAt));
        }

        Assert.Equal(0, await worker.ProcessTenantsOnceAsync());
    }

    [Fact]
    public async Task Promise_to_pay_reminders_preserve_each_tenant_and_recipient()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            context.RecoveryCases.AddRange(
                new RecoveryCase
                {
                    TenantId = _fixture.Data.TenantA.TenantId,
                    StudentId = _fixture.Data.StudentA.StudentId,
                    PendingAmount = 500m,
                    Status = "Pending",
                    PromiseToPayDate = DateTime.UtcNow.Date,
                    CreatedByUserId = _fixture.Data.Users["admin-a"].UserId,
                    CreatedAt = DateTime.UtcNow
                },
                new RecoveryCase
                {
                    TenantId = _fixture.Data.TenantB.TenantId,
                    StudentId = _fixture.Data.StudentB.StudentId,
                    PendingAmount = 700m,
                    Status = "Pending",
                    PromiseToPayDate = DateTime.UtcNow.Date,
                    CreatedByUserId = _fixture.Data.Users["superadmin-b"].UserId,
                    CreatedAt = DateTime.UtcNow
                });
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var worker = new PromiseToPayReminderWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            factory.Services.GetRequiredService<
                ILogger<PromiseToPayReminderWorker>>());
        Assert.Equal(2, await worker.ProcessTenantsOnceAsync());

        await using var verification = _fixture.CreateDbContext();
        var notifications = await verification.Notifications
            .IgnoreQueryFilters()
            .Where(notification => notification.Title == "Promise To Pay Reminder")
            .ToListAsync();
        Assert.Equal(2, notifications.Count);
        Assert.Contains(notifications, notification =>
            notification.TenantId == _fixture.Data.TenantA.TenantId &&
            notification.UserId == _fixture.Data.Users["admin-a"].UserId);
        Assert.Contains(notifications, notification =>
            notification.TenantId == _fixture.Data.TenantB.TenantId &&
            notification.UserId == _fixture.Data.Users["superadmin-b"].UserId);
    }

    [Fact]
    public async Task Concurrent_promise_reminders_claim_once_within_tenant()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            context.RecoveryCases.AddRange(
                CreateRecoveryCase(_fixture.Data.TenantA.TenantId,
                    _fixture.Data.StudentA.StudentId,
                    _fixture.Data.Users["admin-a"].UserId),
                CreateRecoveryCase(_fixture.Data.TenantB.TenantId,
                    _fixture.Data.StudentB.StudentId,
                    _fixture.Data.Users["superadmin-b"].UserId));
            await context.SaveChangesAsync();
        }

        var gate = new ClaimGate("RecoveryCases");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var intercepted = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(gate));
            }));

        await using var firstScope = intercepted.Services.CreateAsyncScope();
        await using var secondScope = intercepted.Services.CreateAsyncScope();
        firstScope.ServiceProvider
            .GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        secondScope.ServiceProvider
            .GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        var firstService = firstScope.ServiceProvider
            .GetRequiredService<IPromiseToPayReminderService>();
        var secondService = secondScope.ServiceProvider
            .GetRequiredService<IPromiseToPayReminderService>();

        var first = firstService.ProcessRemindersAsync();
        int secondResult;
        try
        {
            await gate.WaitForClaimAsync();
            secondResult = await secondService.ProcessRemindersAsync()
                .WaitAsync(TimeSpan.FromSeconds(15));
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(0, await first.WaitAsync(TimeSpan.FromSeconds(15)));
        Assert.Equal(1, secondResult);
        await using var verification = _fixture.CreateDbContext();
        var notification = Assert.Single(await verification.Notifications
            .IgnoreQueryFilters()
            .Where(item => item.Title == "Promise To Pay Reminder")
            .ToListAsync());
        Assert.Equal(_fixture.Data.TenantA.TenantId, notification.TenantId);
        Assert.Equal(_fixture.Data.Users["admin-a"].UserId, notification.UserId);
        var cases = await verification.RecoveryCases.IgnoreQueryFilters().ToListAsync();
        Assert.NotNull(cases.Single(item =>
            item.TenantId == _fixture.Data.TenantA.TenantId).ReminderSentAt);
        Assert.Null(cases.Single(item =>
            item.TenantId == _fixture.Data.TenantB.TenantId).ReminderSentAt);
    }

    [Fact]
    public async Task Promise_notification_failure_rolls_back_claim_and_allows_retry()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            context.RecoveryCases.Add(CreateRecoveryCase(
                _fixture.Data.TenantA.TenantId,
                _fixture.Data.StudentA.StudentId,
                _fixture.Data.Users["admin-a"].UserId));
            await context.SaveChangesAsync();
        }

        var failure = new NotificationFailure();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var intercepted = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(failure));
            }));

        await using (var scope = intercepted.Services.CreateAsyncScope())
        {
            scope.ServiceProvider
                .GetRequiredService<IBackgroundTenantExecutionContext>()
                .SetTenantId(_fixture.Data.TenantA.TenantId);
            var service = scope.ServiceProvider
                .GetRequiredService<IPromiseToPayReminderService>();
            var error = await Assert.ThrowsAsync<DbUpdateException>(
                () => service.ProcessRemindersAsync());
            Assert.IsType<InvalidOperationException>(error.InnerException);
        }

        await using (var verification = _fixture.CreateDbContext())
        {
            Assert.Null((await verification.RecoveryCases.SingleAsync()).ReminderSentAt);
            Assert.False(await verification.Notifications
                .AnyAsync(item => item.Title == "Promise To Pay Reminder"));
        }

        await using var retry = intercepted.Services.CreateAsyncScope();
        retry.ServiceProvider
            .GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        Assert.Equal(1, await retry.ServiceProvider
            .GetRequiredService<IPromiseToPayReminderService>()
            .ProcessRemindersAsync());
    }

    [Fact]
    public async Task Promise_reminders_only_claim_unsent_unrecovered_cases_due_today()
    {
        await _fixture.ResetAndSeedAsync();
        var today = DateTime.UtcNow.Date;
        await using (var context = _fixture.CreateDbContext())
        {
            RecoveryCase MakeCase() => CreateRecoveryCase(
                _fixture.Data.TenantA.TenantId,
                _fixture.Data.StudentA.StudentId,
                _fixture.Data.Users["admin-a"].UserId);
            var due = MakeCase();
            due.PromiseToPayDate = today.AddHours(12);
            var past = MakeCase();
            past.PromiseToPayDate = today.AddDays(-1);
            var future = MakeCase();
            future.PromiseToPayDate = today.AddDays(1);
            var noDate = MakeCase();
            noDate.PromiseToPayDate = null;
            var recovered = MakeCase();
            recovered.Status = "Recovered";
            var sent = MakeCase();
            sent.ReminderSentAt = today;
            context.RecoveryCases.AddRange(due, past, future, noDate, recovered, sent);
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<IPromiseToPayReminderService>();
        Assert.Equal(1, await service.ProcessRemindersAsync());
        Assert.Equal(0, await service.ProcessRemindersAsync());

        await using var verification = _fixture.CreateDbContext();
        Assert.Single(await verification.Notifications
            .Where(item => item.Title == "Promise To Pay Reminder").ToListAsync());
        Assert.Equal(2, await verification.RecoveryCases
            .CountAsync(item => item.ReminderSentAt != null));
    }

    [Theory]
    [InlineData("recovered")]
    [InlineData("rescheduled")]
    [InlineData("already-sent")]
    public async Task Promise_claim_rechecks_eligibility_after_selection(string change)
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            context.RecoveryCases.Add(CreateRecoveryCase(
                _fixture.Data.TenantA.TenantId,
                _fixture.Data.StudentA.StudentId,
                _fixture.Data.Users["admin-a"].UserId));
            await context.SaveChangesAsync();
        }

        var gate = new ClaimGate("RecoveryCases");
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var intercepted = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(gate));
            }));
        await using var scope = intercepted.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<IPromiseToPayReminderService>();
        var processing = service.ProcessRemindersAsync();
        try
        {
            await gate.WaitForClaimAsync();
            await using var context = _fixture.CreateDbContext();
            var recoveryCase = await context.RecoveryCases.SingleAsync();
            if (change == "recovered")
            {
                recoveryCase.Status = "Recovered";
            }
            else if (change == "rescheduled")
            {
                recoveryCase.PromiseToPayDate = DateTime.UtcNow.Date.AddDays(1);
            }
            else
            {
                recoveryCase.ReminderSentAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync();
        }
        finally
        {
            gate.Release();
        }

        Assert.Equal(0, await processing.WaitAsync(TimeSpan.FromSeconds(15)));
        await using var verification = _fixture.CreateDbContext();
        Assert.False(await verification.Notifications
            .AnyAsync(item => item.Title == "Promise To Pay Reminder"));
    }

    [Fact]
    public async Task Inactive_tenants_are_not_processed()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            foreach (var assignment in await context.StudentFeeAssignments
                         .IgnoreQueryFilters()
                         .ToListAsync())
            {
                assignment.DueDate = DateTime.UtcNow.Date.AddDays(-1);
            }

            var tenantB = await context.Tenants.SingleAsync(
                tenant => tenant.TenantId == _fixture.Data.TenantB.TenantId);
            tenantB.IsActive = false;
            await context.SaveChangesAsync();
        }

        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var worker = new FeeDueReminderWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            factory.Services.GetRequiredService<
                ILogger<FeeDueReminderWorker>>());

        Assert.Equal(1, await worker.ProcessTenantsOnceAsync());

        await using var verification = _fixture.CreateDbContext();
        var notifications = await verification.Notifications
            .IgnoreQueryFilters()
            .Where(notification => notification.Title == "Fee Due Reminder")
            .ToListAsync();
        Assert.Single(notifications);
        Assert.Equal(_fixture.Data.TenantA.TenantId, notifications[0].TenantId);
        var assignments = await verification.StudentFeeAssignments
            .IgnoreQueryFilters()
            .ToListAsync();
        Assert.NotNull(assignments.Single(item =>
            item.TenantId == _fixture.Data.TenantA.TenantId).ReminderSentAt);
        Assert.Null(assignments.Single(item =>
            item.TenantId == _fixture.Data.TenantB.TenantId).ReminderSentAt);
    }

    [Fact]
    public async Task Concurrent_runs_claim_one_reminder_and_remain_tenant_scoped()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            foreach (var assignment in await context.StudentFeeAssignments
                         .IgnoreQueryFilters()
                         .ToListAsync())
            {
                assignment.DueDate = DateTime.UtcNow.Date.AddDays(-1);
            }

            await context.SaveChangesAsync();
        }

        var gate = new ClaimGate();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var intercepted = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(gate));
            }));

        await using var firstScope = intercepted.Services.CreateAsyncScope();
        await using var secondScope = intercepted.Services.CreateAsyncScope();
        firstScope.ServiceProvider
            .GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        secondScope.ServiceProvider
            .GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(_fixture.Data.TenantA.TenantId);
        var firstService = firstScope.ServiceProvider
            .GetRequiredService<IFeeDueReminderService>();
        var secondService = secondScope.ServiceProvider
            .GetRequiredService<IFeeDueReminderService>();

        var first = firstService.ProcessRemindersAsync();
        int secondResult;
        try
        {
            await gate.WaitForClaimAsync();
            secondResult = await secondService.ProcessRemindersAsync()
                .WaitAsync(TimeSpan.FromSeconds(15));
        }
        finally
        {
            gate.Release();
        }

        var firstResult = await first.WaitAsync(TimeSpan.FromSeconds(15));
        Assert.Equal(0, firstResult);
        Assert.Equal(1, secondResult);

        await using var verification = _fixture.CreateDbContext();
        var notifications = await verification.Notifications
            .IgnoreQueryFilters()
            .Where(item => item.Title == "Fee Due Reminder")
            .ToListAsync();
        Assert.Equal(_fixture.Data.TenantA.TenantId,
            Assert.Single(notifications).TenantId);
        var assignments = await verification.StudentFeeAssignments
            .IgnoreQueryFilters()
            .ToListAsync();
        Assert.NotNull(assignments.Single(item =>
            item.TenantId == _fixture.Data.TenantA.TenantId).ReminderSentAt);
        Assert.Null(assignments.Single(item =>
            item.TenantId == _fixture.Data.TenantB.TenantId).ReminderSentAt);
    }

    [Fact]
    public async Task Notification_save_failure_rolls_back_claim_and_allows_retry()
    {
        await _fixture.ResetAndSeedAsync();
        await using (var context = _fixture.CreateDbContext())
        {
            var assignment = await context.StudentFeeAssignments.SingleAsync();
            assignment.DueDate = DateTime.UtcNow.Date.AddDays(-1);
            await context.SaveChangesAsync();
        }

        var failure = new NotificationFailure();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        using var intercepted = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<HostelDbContext>();
                services.RemoveAll<DbContextOptions<HostelDbContext>>();
                services.AddDbContext<HostelDbContext>(options => options
                    .UseNpgsql(_fixture.ConnectionString)
                    .AddInterceptors(failure));
            }));

        await using (var scope = intercepted.Services.CreateAsyncScope())
        {
            scope.ServiceProvider
                .GetRequiredService<IBackgroundTenantExecutionContext>()
                .SetTenantId(_fixture.Data.TenantA.TenantId);
            var service = scope.ServiceProvider
                .GetRequiredService<IFeeDueReminderService>();
            var error = await Assert.ThrowsAsync<DbUpdateException>(
                () => service.ProcessRemindersAsync());
            Assert.IsType<InvalidOperationException>(error.InnerException);
        }

        await using (var verification = _fixture.CreateDbContext())
        {
            Assert.Null((await verification.StudentFeeAssignments.SingleAsync())
                .ReminderSentAt);
            Assert.False(await verification.Notifications
                .AnyAsync(item => item.Title == "Fee Due Reminder"));
        }

        await using (var retry = intercepted.Services.CreateAsyncScope())
        {
            retry.ServiceProvider
                .GetRequiredService<IBackgroundTenantExecutionContext>()
                .SetTenantId(_fixture.Data.TenantA.TenantId);
            Assert.Equal(1, await retry.ServiceProvider
                .GetRequiredService<IFeeDueReminderService>()
                .ProcessRemindersAsync());
        }
    }

    [Fact]
    public async Task Worker_tenant_context_is_applied_to_the_transaction()
    {
        await _fixture.ResetAndSeedAsync();
        using var factory = new ApiFactory(_fixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();
        var tenantId = _fixture.Data.TenantB.TenantId;
        scope.ServiceProvider
            .GetRequiredService<IBackgroundTenantExecutionContext>()
            .SetTenantId(tenantId);
        var context = scope.ServiceProvider.GetRequiredService<HostelDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var currentTenant = await context.Database.SqlQueryRaw<string>(
                "SELECT current_setting('app.tenant_id', true) AS \"Value\"")
                .SingleAsync();
            Assert.Equal(tenantId.ToString(), currentTenant);
        });
    }

    private static RecoveryCase CreateRecoveryCase(
        long tenantId,
        long studentId,
        long userId) => new()
    {
        TenantId = tenantId,
        StudentId = studentId,
        CreatedByUserId = userId,
        CreatedAt = DateTime.UtcNow,
        PromiseToPayDate = DateTime.UtcNow.Date,
        PendingAmount = 500m,
        Status = "Pending"
    };

    private sealed class ClaimGate(string table = "StudentFeeAssignments")
        : DbCommandInterceptor
    {
        private readonly TaskCompletionSource _reached =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _held;

        public Task WaitForClaimAsync() =>
            _reached.Task.WaitAsync(TimeSpan.FromSeconds(15));

        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains(
                    $"UPDATE \"{table}\"",
                    StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _held, 1, 0) == 0)
            {
                _reached.TrySetResult();
                await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }

            return await base.NonQueryExecutingAsync(
                command, eventData, result, cancellationToken);
        }
    }

    private sealed class NotificationFailure : DbCommandInterceptor
    {
        private int _armed = 1;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains(
                    "INSERT INTO \"Notifications\"",
                    StringComparison.OrdinalIgnoreCase) &&
                Interlocked.CompareExchange(ref _armed, 0, 1) == 1)
            {
                throw new InvalidOperationException("Injected notification failure.");
            }

            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
