using AlphaOutcomeBot.Bot.Keyboards;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace AlphaOutcomeBot.Bot.Handlers;

public class MarketsHandler
{
    private readonly ITelegramBotClient _botClient;
    private readonly IMarketService _marketService;
    private readonly IBettingService _bettingService;
    private readonly BetStateService _betState;
    public MarketsHandler(
    ITelegramBotClient botClient,
    IMarketService marketService,
    IBettingService bettingService,
    BetStateService betState)
    {
        _botClient = botClient;
        _marketService = marketService;
        _bettingService = bettingService;
        _betState = betState;
    }

    public async Task HandleCallbackAsync(CallbackQuery query, CancellationToken ct)
    {
        var data = query.Data!;

        if (data == "markets_open")
            await ShowMarketsList(query, ct);

        else if (data.StartsWith("market_"))
        {
            var marketId = Guid.Parse(data.Replace("market_", ""));
            await ShowMarketDetail(query, marketId, ct);
        }
    }

    private async Task ShowMarketsList(CallbackQuery query, CancellationToken ct)
    {
        var markets = await _marketService.GetMarketsAsync(MarketStatus.Open);

        if (!markets.Any())
        {
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                "😔 Активных рынков пока нет\\.",
                parseMode: ParseMode.MarkdownV2,
                replyMarkup: BotKeyboards.BackToMarkets(),
                cancellationToken: ct);
            return;
        }

        var keyboard = new Telegram.Bot.Types.ReplyMarkups.InlineKeyboardMarkup(
            markets.Select(m => new[]
            {
                Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                    .WithCallbackData($"📊 {m.Title}", $"market_{m.Id}")
            }).Append(new[]
            {
                Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                    .WithCallbackData("🏠 Главное меню", "main_menu")
            }).ToArray());

        await _botClient.EditMessageTextAsync(
            query.Message!.Chat.Id,
            query.Message.MessageId,
            "🔥 *Активные рынки:*\nВыбери рынок чтобы сделать ставку",
            parseMode: ParseMode.MarkdownV2,
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task ShowMarketDetail(CallbackQuery query, Guid marketId, CancellationToken ct)
    {
        var market = await _marketService.GetMarketByIdAsync(marketId);
        if (market is null) return;

        var oddsText = "";
        foreach (var outcome in market.Outcomes)
        {
            var odds = await _bettingService.GetOddsAsync(outcome.Id);
            oddsText += $"  {outcome.Title}: {odds * 100:F1}%\n";
        }

        var text = $"📊 {market.Title}\n\n" +
                   $"📝 {market.Description}\n\n" +
                   $"📈 Вероятности:\n{oddsText}\n" +
                   $"⏰ Дата резолюции: {market.ResolutionDate:dd.MM.yyyy}";

        var outcomes = market.Outcomes
    .Select(o =>
    {
        var key = _betState.StoreCallback(market.Id, o.Id);
        return (key, o.Title);
    })
    .ToList();

        await _botClient.EditMessageTextAsync(
            query.Message!.Chat.Id,
            query.Message.MessageId,
            text,
            replyMarkup: BotKeyboards.MarketActions(outcomes),
            cancellationToken: ct);
    }

    private string EscapeMarkdown(string text) =>
    text
        .Replace("\\", "\\\\")
        .Replace("_", "\\_")
        .Replace("*", "\\*")
        .Replace("[", "\\[")
        .Replace("]", "\\]")
        .Replace("(", "\\(")
        .Replace(")", "\\)")
        .Replace("~", "\\~")
        .Replace("`", "\\`")
        .Replace(">", "\\>")
        .Replace("#", "\\#")
        .Replace("+", "\\+")
        .Replace("-", "\\-")
        .Replace("=", "\\=")
        .Replace("|", "\\|")
        .Replace("{", "\\{")
        .Replace("}", "\\}")
        .Replace(".", "\\.")
        .Replace("!", "\\!");
}