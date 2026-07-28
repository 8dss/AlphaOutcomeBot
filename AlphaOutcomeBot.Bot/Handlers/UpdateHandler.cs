using AlphaOutcomeBot.Bot.Handlers;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Shared.Enums;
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
    private readonly IUserRepository _userRepository;
    private readonly ITransactionRepository _transactionRepository;

    public UpdateHandler(
        ITelegramBotClient botClient,
        StartHandler startHandler,
        MarketsHandler marketsHandler,
        BetHandler betHandler,
        AdminHandler adminHandler,
        BetStateService betState,
        IUserRepository userRepository,
        ITransactionRepository transactionRepository,
        ILogger<UpdateHandler> logger)
    {
        _botClient = botClient;
        _startHandler = startHandler;
        _marketsHandler = marketsHandler;
        _betHandler = betHandler;
        _adminHandler = adminHandler;
        _betState = betState;
        _userRepository = userRepository;
        _transactionRepository = transactionRepository;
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

            else if (update.Type == UpdateType.PreCheckoutQuery && update.PreCheckoutQuery != null)
            {
                await _botClient.AnswerPreCheckoutQueryAsync(update.PreCheckoutQuery.Id, cancellationToken: ct);
            }
            else if (update.Type == UpdateType.Message && update.Message?.SuccessfulPayment != null)
            {
                await HandleSuccessfulPayment(update.Message, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обработке update");
        }
    }

    private async Task HandleSuccessfulPayment(Message message, CancellationToken ct)
    {
        var payment = message.SuccessfulPayment!;
        var payload = payment.InvoicePayload;
        var parts = payload.Split(':');
        if (parts.Length != 2 || !long.TryParse(parts[0], out var userId) || !int.TryParse(parts[1], out var stars))
            return;

        var usdAmount = stars * 0.02m;
        var user = await _userRepository.GetByIdAsync(userId);
        if (user is null) return;

        user.Balance += usdAmount;
        await _userRepository.UpdateAsync(user);

        await _transactionRepository.CreateAsync(new Transaction
        {
            UserId = userId,
            Type = TransactionType.Deposit,
            Amount = usdAmount,
            Description = $"Пополнение через Stars ({stars})",
            CreatedAt = DateTime.UtcNow
        });

        await _botClient.SendTextMessageAsync(
            message.Chat.Id,
            $"Баланс пополнен на ${usdAmount:F2} через Telegram Stars!",
            cancellationToken: ct);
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