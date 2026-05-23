using Telegram.Bot.Types.ReplyMarkups;

namespace AlphaOutcomeBot.Bot.Keyboards;

public static class BotKeyboards
{
    public static InlineKeyboardMarkup MainMenu() =>
        new(new[]
        {
            new[] { InlineKeyboardButton.WithCallbackData("🔥 Активные рынки", "markets_open") },
            new[] { InlineKeyboardButton.WithCallbackData("💼 Мои ставки", "my_bets") },
            new[] { InlineKeyboardButton.WithCallbackData("💰 Мой баланс", "my_balance") }
        });

    public static InlineKeyboardMarkup MarketActions(List<(string CallbackKey, string Title)> outcomes) =>
    new(outcomes
        .Select(o => new[]
        {
            InlineKeyboardButton.WithCallbackData(
                $"Поставить на {o.Title}",
                $"bet_{o.CallbackKey}")
        })
        .Append(new[]
        {
            InlineKeyboardButton.WithCallbackData("◀️ Назад", "markets_open")
        })
        .ToArray());

    public static InlineKeyboardMarkup BackToMarkets() =>
        new(new[]
        {
            new[] { InlineKeyboardButton.WithCallbackData("◀️ К рынкам", "markets_open") },
            new[] { InlineKeyboardButton.WithCallbackData("🏠 Главное меню", "main_menu") }
        });

    public static InlineKeyboardMarkup ConfirmBet(Guid marketId, Guid outcomeId, decimal amount) =>
        new(new[]
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData("✅ Подтвердить", $"confirm_bet_{marketId}_{outcomeId}_{amount}"),
                InlineKeyboardButton.WithCallbackData("❌ Отмена", $"market_{marketId}")
            }
        });
}