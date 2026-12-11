namespace MaaChhatralaya.Application.Contracts;

public interface IPromiseToPayReminderService
{
    Task<int>
        ProcessRemindersAsync();
}