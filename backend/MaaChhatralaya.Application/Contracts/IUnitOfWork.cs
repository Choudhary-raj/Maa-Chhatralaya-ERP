namespace MaaChhatralaya.Application.Contracts;

public interface IUnitOfWork
{
    Task ExecuteInTransactionAsync(Func<Task> operation);
}
