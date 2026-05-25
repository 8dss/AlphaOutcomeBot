namespace AlphaOutcomeBot.Core.Interfaces.Services;

public interface INotificationService
{
    Task SendAsync(long userId, string message);
}