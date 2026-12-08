namespace MaaChhatralaya.Application.Contracts;

public interface IFeeDueReminderService
{
    Task<int> ProcessRemindersAsync();
}