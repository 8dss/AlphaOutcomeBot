using AlphaOutcomeBot.Bot.Handlers;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace AlphaOutcomeBot.Bot.Handlers;

public class UpdateHandler
{
    private readonly ITelegramBotClient _botClient;
    private readonly StartHandler _startHandler;
    private readonly MarketsHandler _marketsHandler;
    private readonly BetHandler _betHandler;
    private readonly ILogger<UpdateHandler> _logger;
    private readonly AdminHandler _adminHandler;
    private readonly BetStateService _betState;

    public UpdateHandler(
        ITelegramBotClient botClient,
        StartHandler startHandler,
        MarketsHandler marketsHandler,
        BetHandler betHandler,
        AdminHandler adminHandler,
        BetStateService betState,
        ILogger<UpdateHandler> logger)
    {
        _botClient = botClient;
        _startHandler = startHandler;
        _marketsHandler = marketsHandler;
        _betHandler = betHandler;
        _adminHandler = adminHandler;
        _betState = betState;
        _logger = logger;
    }

    public async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
    {
        try
        {
            if (update.Type == UpdateType.Message && update.Message?.Text != null)
                await HandleMessageAsync(update.Message, ct);

            else if (update.Type == UpdateType.CallbackQuery && update.CallbackQuery != null)
                await HandleCallbackAsync(update.CallbackQuery, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обработке update");
        }
    }

    private async Task HandleMessageAsync(Message message, CancellationToken ct)
    {
        var text = message.Text!;
        var userId = message.From!.Id;

        if (text == "/start")
            await _startHandler.HandleAsync(message, ct);

        else if (text == "/admin" || text == "/newmarket")
            await _adminHandler.HandleMessageAsync(message, ct);

        else if (text.StartsWith("/deposit"))
            await _adminHandler.HandleDepositCommand(message, ct);

        // сначала проверяем есть ли pending ставка
        else if (_betState.TryGet(userId, out _))
            await _betHandler.HandleMessageAsync(message, ct);

        // потом проверяем создание рынка у админа
        else if (_adminHandler.IsAdmin(userId))
            await _adminHandler.HandleMessageAsync(message, ct);

        else
            await _betHandler.HandleMessageAsync(message, ct);
    }

    private async Task HandleCallbackAsync(CallbackQuery query, CancellationToken ct)
    {
        var data = query.Data!;

        if (data == "main_menu")
            await _startHandler.HandleCallbackAsync(query, ct);

        else if (data.StartsWith("admin_"))
            await _adminHandler.HandleCallbackAsync(query, ct);

        else if (data.StartsWith("markets_") || data.StartsWith("market_"))
            await _marketsHandler.HandleCallbackAsync(query, ct);

        else if (data.StartsWith("bet_") || data.StartsWith("confirm_"))
            await _betHandler.HandleCallbackAsync(query, ct);

        else if (data == "my_bets" || data == "my_balance")
            await _startHandler.HandleCallbackAsync(query, ct);

        await _botClient.AnswerCallbackQueryAsync(query.Id, cancellationToken: ct);
    }

    public Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, CancellationToken ct)
    {
        _logger.LogError(exception, "Ошибка polling");
        return Task.CompletedTask;
    }
}