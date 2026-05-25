using AlphaOutcomeBot.Core.Interfaces.Services;
using Telegram.Bot;

namespace AlphaOutcomeBot.Bot.Services;

public class NotificationService : INotificationService
{
    private readonly ITelegramBotClient _botClient;

    public NotificationService(ITelegramBotClient botClient)
    {
        _botClient = botClient;
    }

    public async Task SendAsync(long userId, string message)
    {
        try
        {
            await _botClient.SendTextMessageAsync(userId, message);
        }
        catch
        {
            // юзер заблокировал бота — игнорируем
        }
    }
}