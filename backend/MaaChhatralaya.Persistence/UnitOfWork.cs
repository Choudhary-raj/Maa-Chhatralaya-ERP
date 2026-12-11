using System.Globalization;
using MaaChhatralaya.Application.Common;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace MaaChhatralaya.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly HostelDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public UnitOfWork(
        HostelDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task ExecuteInTransactionAsync(Func<Task> operation)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);

        try
        {
            var tenantId = _currentUserService.TenantId;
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
