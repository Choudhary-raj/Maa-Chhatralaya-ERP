using System.Globalization;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly HostelDbContext _context;
    private readonly ITenantExecutionContext _tenantExecutionContext;

    public UnitOfWork(
        HostelDbContext context,
        ITenantExecutionContext tenantExecutionContext)
    {
        _context = context;
        _tenantExecutionContext = tenantExecutionContext;
    }

    public async Task ExecuteInTransactionAsync(Func<Task> operation,
        System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.ReadCommitted)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                isolationLevel);

        try
        {
            var tenantId = _tenantExecutionContext.TenantId;
            var tenantContext = tenantId > 0
                ? tenantId.ToString(CultureInfo.InvariantCulture)
                : string.Empty;

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('app.tenant_id', {tenantContext}, true);");

            await operation();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
