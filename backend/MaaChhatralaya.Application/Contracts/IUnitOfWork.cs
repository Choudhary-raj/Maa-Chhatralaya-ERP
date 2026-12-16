namespace MaaChhatralaya.Application.Contracts;

public interface IUnitOfWork
{
    Task ExecuteInTransactionAsync(Func<Task> operation,
        System.Data.IsolationLevel isolationLevel = System.Data.IsolationLevel.ReadCommitted);
}
