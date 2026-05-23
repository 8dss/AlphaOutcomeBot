using AlphaOutcomeBot.Bot.Keyboards;
using AlphaOutcomeBot.Core.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace AlphaOutcomeBot.Bot.Handlers;

public class StartHandler
{
    private readonly ITelegramBotClient _botClient;
    private readonly IUserService _userService;
    private readonly IBettingService _bettingService;

    public StartHandler(
        ITelegramBotClient botClient,
        IUserService userService,
        IBettingService bettingService)
    {
        _botClient = botClient;
        _userService = userService;
        _bettingService = bettingService;
    }

    public async Task HandleAsync(Message message, CancellationToken ct)
    {
        var user = message.From!;

        await _userService.GetOrCreateUserAsync(
            user.Id,
            user.Username ?? "",
            user.FirstName);

        await _botClient.SendTextMessageAsync(
            message.Chat.Id,
            $"👋 Привет, *{user.FirstName}*\\!\n\n" +
            "Добро пожаловать в *AlphaOutcomeBot* 🎯\n" +
            "Ставь на события и зарабатывай\\.\n\n" +
            "Выбери действие:",
            parseMode: ParseMode.MarkdownV2,
            replyMarkup: BotKeyboards.MainMenu(),
            cancellationToken: ct);
    }

    public async Task HandleCallbackAsync(CallbackQuery query, CancellationToken ct)
    {
        var data = query.Data!;
        var userId = query.From.Id;

        if (data == "main_menu")
        {
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                "🏠 Главное меню — выбери действие:",
                replyMarkup: BotKeyboards.MainMenu(),
                cancellationToken: ct);
        }
        else if (data == "my_balance")
        {
            var balance = await _userService.GetBalanceAsync(userId);
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                $"💰 Твой баланс: *${balance:F2}*",
                parseMode: ParseMode.MarkdownV2,
                replyMarkup: BotKeyboards.BackToMarkets(),
                cancellationToken: ct);
        }
        else if (data == "my_bets")
        {
            var bets = await _bettingService.GetBetsByUserIdAsync(userId);

            if (!bets.Any())
            {
                await _botClient.EditMessageTextAsync(
                    query.Message!.Chat.Id,
                    query.Message.MessageId,
                    "📭 У тебя пока нет активных ставок\\.",
                    parseMode: ParseMode.MarkdownV2,
                    replyMarkup: BotKeyboards.BackToMarkets(),
                    cancellationToken: ct);
                return;
            }

            var text = "💼 *Твои ставки:*\n\n" + string.Join("\n", bets.Select(b =>
                $"• {b.Market.Title}\n" +
                $"  Исход: {b.Outcome.Title} | Сумма: ${b.Amount:F2} | {b.Status}"));

            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                text,
                parseMode: ParseMode.MarkdownV2,
                replyMarkup: BotKeyboards.BackToMarkets(),
                cancellationToken: ct);
        }
    }
}