using AlphaOutcomeBot.Bot.Keyboards;
using AlphaOutcomeBot.Core.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace AlphaOutcomeBot.Bot.Handlers;

public class BetHandler
{
    private readonly ITelegramBotClient _botClient;
    private readonly IBettingService _bettingService;
    private readonly IUserService _userService;

    // временное хранилище пока юзер вводит сумму
    private readonly BetStateService _betState;

    public BetHandler(
        ITelegramBotClient botClient,
        IBettingService bettingService,
        IUserService userService,
        BetStateService betState)
    {
        _botClient = botClient;
        _bettingService = bettingService;
        _userService = userService;
        _betState = betState;
    }

    public async Task HandleCallbackAsync(CallbackQuery query, CancellationToken ct)
    {
        var data = query.Data!;
        var userId = query.From.Id;

        if (data.StartsWith("bet_"))
        {
            var key = data.Replace("bet_", "");

            if (!_betState.TryGetCallback(key, out var callback))
            {
                await _botClient.EditMessageTextAsync(
                    query.Message!.Chat.Id,
                    query.Message.MessageId,
                    "❌ Устаревшая кнопка, открой рынок заново.",
                    replyMarkup: BotKeyboards.BackToMarkets(),
                    cancellationToken: ct);
                return;
            }

            var marketId = callback.MarketId;
            var outcomeId = callback.OutcomeId;

            _betState.Set(userId, marketId, outcomeId);

            var balance = await _userService.GetBalanceAsync(userId);
            var odds = await _bettingService.GetOddsAsync(outcomeId);

            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                $"Введи сумму ставки\n\n" +
                $"Твой баланс: ${balance:F2}\n" +
                $"Вероятность: {odds * 100:F1}%\n\n" +
                $"Минимальная ставка: $0.50\n\n" +
                $"Напиши сумму в ответном сообщении:",
                replyMarkup: BotKeyboards.BackToMarkets(),
                cancellationToken: ct);
        }
        else if (data.StartsWith("confirm_"))
        {
            var parts = data.Split('_');
            var confirmKey = parts[1];
            var amount = decimal.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);

            if (!_betState.TryGetCallback(confirmKey, out var callback))
            {
                await _botClient.EditMessageTextAsync(
                    query.Message!.Chat.Id,
                    query.Message.MessageId,
                    "❌ Устаревшая кнопка, начни заново.",
                    replyMarkup: BotKeyboards.BackToMarkets(),
                    cancellationToken: ct);
                return;
            }

            try
            {
                var bet = await _bettingService.PlaceBetAsync(userId, callback.OutcomeId, amount);
                var balance = await _userService.GetBalanceAsync(userId);
                var payout = await _bettingService.CalculatePotentialPayoutAsync(callback.OutcomeId, amount);

                _betState.Remove(userId);

                await _botClient.EditMessageTextAsync(
                    query.Message!.Chat.Id,
                    query.Message.MessageId,
                    $"✅ Ставка принята!\n\n" +
                    $"Сумма: ${amount:F2}\n" +
                    $"Потенциальный выигрыш: ${payout:F2}\n" +
                    $"Остаток баланса: ${balance:F2}",
                    replyMarkup: BotKeyboards.BackToMarkets(),
                    cancellationToken: ct);
            }
            catch (Exception ex)
            {
                await _botClient.EditMessageTextAsync(
                    query.Message!.Chat.Id,
                    query.Message.MessageId,
                    $"❌ Ошибка: {ex.Message}",
                    replyMarkup: BotKeyboards.BackToMarkets(),
                    cancellationToken: ct);
            }
        }
    }

    public async Task HandleMessageAsync(Message message, CancellationToken ct)
    {
        var userId = message.From!.Id;

        if (!_betState.TryGet(userId, out var pending))
            return;

        if (!decimal.TryParse(message.Text, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var amount))
        {
            await _botClient.SendTextMessageAsync(
                message.Chat.Id,
                "❌ Введи корректную сумму, например: 5.00",
                cancellationToken: ct);
            return;
        }

        var payout = await _bettingService.CalculatePotentialPayoutAsync(pending.OutcomeId, amount);
        var confirmKey = _betState.StoreCallback(pending.MarketId, pending.OutcomeId);

        await _botClient.SendTextMessageAsync(
            message.Chat.Id,
            $"Подтверди ставку:\n\n" +
            $"Сумма: ${amount:F2}\n" +
            $"Потенциальный выигрыш: ${payout:F2}",
            replyMarkup: new Telegram.Bot.Types.ReplyMarkups.InlineKeyboardMarkup(new[]
            {
            new[]
            {
                InlineKeyboardButton.WithCallbackData("✅ Подтвердить", $"confirm_{confirmKey}_{amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}"),
                InlineKeyboardButton.WithCallbackData("❌ Отмена", "markets_open")
            }
            }),
            cancellationToken: ct);
    }
}