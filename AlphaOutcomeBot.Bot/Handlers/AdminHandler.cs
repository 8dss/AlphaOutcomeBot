using AlphaOutcomeBot.Bot.Keyboards;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace AlphaOutcomeBot.Bot.Handlers;

public class AdminHandler
{
    private readonly ITelegramBotClient _botClient;
    private readonly IMarketService _marketService;
    private readonly IResolutionService _resolutionService;
    private readonly IUserService _userService;
    private readonly BetStateService _betState;
    private readonly long _adminId;

    // состояния создания рынка
    private static readonly Dictionary<long, AdminCreateMarketState> _createStates = new();

    public AdminHandler(
        ITelegramBotClient botClient,
        IMarketService marketService,
        IResolutionService resolutionService,
        IUserService userService,
        BetStateService betState,
        IConfiguration configuration)
    {
        _botClient = botClient;
        _marketService = marketService;
        _resolutionService = resolutionService;
        _userService = userService;
        _betState = betState;
        _adminId = configuration.GetValue<long>("BotConfiguration:AdminId");
    }

    public bool IsAdmin(long userId) => userId == _adminId;

    public async Task HandleMessageAsync(Message message, CancellationToken ct)
    {
        var userId = message.From!.Id;
        var text = message.Text!;

        if (!IsAdmin(userId)) return;

        // если идёт процесс создания рынка
        if (_createStates.TryGetValue(userId, out var state))
        {
            await HandleCreateMarketStep(message, state, ct);
            return;
        }

        switch (text)
        {
            case "/admin":
                await ShowAdminMenu(message.Chat.Id, ct);
                break;

            case "/newmarket":
                _createStates[userId] = new AdminCreateMarketState();
                await _botClient.SendTextMessageAsync(
                    message.Chat.Id,
                    "📝 Создание нового рынка\n\nШаг 1/4: Введи название рынка:",
                    cancellationToken: ct);
                break;
        }
    }

    public async Task HandleCallbackAsync(CallbackQuery query, CancellationToken ct)
    {
        var userId = query.From.Id;
        if (!IsAdmin(userId)) return;

        var data = query.Data!;

        if (data == "admin_menu")
            await ShowAdminMenu(query.Message!.Chat.Id, ct);

        else if (data == "admin_markets")
            await ShowAdminMarkets(query, ct);

        else if (data == "admin_pending")
            await ShowPendingMarkets(query, ct);

        else if (data.StartsWith("admin_approve_"))
        {
            var marketId = Guid.Parse(data.Replace("admin_approve_", ""));
            await ApproveMarket(query, marketId, ct);
        }

        else if (data.StartsWith("admin_reject_"))
        {
            var marketId = Guid.Parse(data.Replace("admin_reject_", ""));
            await RejectMarket(query, marketId, ct);
        }

        else if (data.StartsWith("admin_resolve_"))
        {
            var marketId = Guid.Parse(data.Replace("admin_resolve_", ""));
            await ShowResolveOptions(query, marketId, ct);
        }

        else if (data.StartsWith("admin_cr_"))
        {
            var key = data.Replace("admin_cr_", "");
            if (!_betState.TryGetAdminCallback(key, out var callback)) return;
            await ResolveMarket(query, callback.MarketId, callback.OutcomeId, ct);
        }

        else if (data == "admin_deposit")
        {
            await _botClient.SendTextMessageAsync(
                query.Message!.Chat.Id,
                "💰 Введи команду для пополнения баланса:\n\n/deposit {telegramId} {сумма}\n\nПример: /deposit 123456789 50",
                cancellationToken: ct);
        }
        else if (data == "admin_newmarket")
        {
            _createStates[userId] = new AdminCreateMarketState();
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                "📝 Создание нового рынка\n\nШаг 1/4: Введи название рынка:",
                cancellationToken: ct);
        }
    }

    private async Task ShowAdminMenu(long chatId, CancellationToken ct)
    {
        var keyboard = new Telegram.Bot.Types.ReplyMarkups.InlineKeyboardMarkup(new[]
        {
            new[] { Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton.WithCallbackData("➕ Создать рынок", "admin_newmarket") },
            new[] { Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton.WithCallbackData("⏳ Одобрить рынки", "admin_pending") },
            new[] { Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton.WithCallbackData("⚖️ Резолюция рынков", "admin_markets") },
            new[] { Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton.WithCallbackData("💰 Пополнить баланс", "admin_deposit") }
        });

        await _botClient.SendTextMessageAsync(
            chatId,
            "🔧 Админ панель",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task ShowAdminMarkets(CallbackQuery query, CancellationToken ct)
    {
        var markets = await _marketService.GetMarketsAsync(MarketStatus.Open);

        if (!markets.Any())
        {
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                "Нет открытых рынков для резолюции.",
                cancellationToken: ct);
            return;
        }

        var keyboard = new Telegram.Bot.Types.ReplyMarkups.InlineKeyboardMarkup(
            markets.Select(m => new[]
            {
                Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                    .WithCallbackData($"⚖️ {m.Title}", $"admin_resolve_{m.Id}")
            }).ToArray());

        await _botClient.EditMessageTextAsync(
            query.Message!.Chat.Id,
            query.Message.MessageId,
            "Выбери рынок для резолюции:",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task ShowResolveOptions(CallbackQuery query, Guid marketId, CancellationToken ct)
    {
        var market = await _marketService.GetMarketByIdAsync(marketId);
        if (market is null) return;

        var keyboard = new Telegram.Bot.Types.ReplyMarkups.InlineKeyboardMarkup(
            market.Outcomes.Select(o =>
            {
                var key = _betState.StoreAdminCallback(marketId, o.Id);
                return new[]
                {
                Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                    .WithCallbackData($"✅ {o.Title}", $"admin_cr_{key}")
                };
            }).Append(new[]
            {
            Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                .WithCallbackData("◀️ Назад", "admin_markets")
            }).ToArray());

        await _botClient.EditMessageTextAsync(
            query.Message!.Chat.Id,
            query.Message.MessageId,
            $"Рынок: {market.Title}\n\nКакой исход победил?",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task ResolveMarket(CallbackQuery query, Guid marketId, Guid winningOutcomeId, CancellationToken ct)
    {
        await _resolutionService.ResolveMarketAsync(marketId, winningOutcomeId);

        var market = await _marketService.GetMarketByIdAsync(marketId);
        var outcome = market!.Outcomes.First(o => o.Id == winningOutcomeId);

        await _botClient.EditMessageTextAsync(
            query.Message!.Chat.Id,
            query.Message.MessageId,
            $"✅ Рынок завершён!\n\n{market.Title}\nПобедил: {outcome.Title}",
            cancellationToken: ct);
    }

    private async Task ShowPendingMarkets(CallbackQuery query, CancellationToken ct)
    {
        var markets = await _marketService.GetMarketsAsync(MarketStatus.Pending);

        if (!markets.Any())
        {
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                "Нет ожидающих одобрения рынков.",
                cancellationToken: ct);
            return;
        }

        var kb = new Telegram.Bot.Types.ReplyMarkups.InlineKeyboardMarkup(
            markets.Select(m =>
            {
                var desc = m.CreatorUserId.HasValue ? $"(создан пользователем {m.CreatorUserId})" : "";
                return new[]
                {
                    Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                        .WithCallbackData($"✅ {m.Title} {desc}", $"admin_approve_{m.Id}"),
                    Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                        .WithCallbackData($"❌ Отклонить", $"admin_reject_{m.Id}")
                };
            }).Append(new[]
            {
                Telegram.Bot.Types.ReplyMarkups.InlineKeyboardButton
                    .WithCallbackData("◀️ Назад", "admin_menu")
            }).ToArray());

        await _botClient.EditMessageTextAsync(
            query.Message!.Chat.Id,
            query.Message.MessageId,
            "Ожидающие одобрения рынки:",
            replyMarkup: kb,
            cancellationToken: ct);
    }

    private async Task ApproveMarket(CallbackQuery query, Guid marketId, CancellationToken ct)
    {
        try
        {
            await _marketService.ApproveMarketAsync(marketId);
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                "✅ Рынок одобрен и открыт для торговли.",
                cancellationToken: ct);

            // уведомить создателя
            var market = await _marketService.GetMarketByIdAsync(marketId);
            if (market?.CreatorUserId != null)
            {
                try
                {
                    await _botClient.SendTextMessageAsync(
                        market.CreatorUserId.Value,
                        $"✅ Ваш рынок «{market.Title}» одобрен и открыт для торговли!",
                        cancellationToken: ct);
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                $"❌ Ошибка: {ex.Message}",
                cancellationToken: ct);
        }
    }

    private async Task RejectMarket(CallbackQuery query, Guid marketId, CancellationToken ct)
    {
        try
        {
            var market = await _marketService.GetMarketByIdAsync(marketId);
            await _marketService.RejectMarketAsync(marketId);

            var chatId = query.Message!.Chat.Id;
            await _botClient.EditMessageTextAsync(
                chatId,
                query.Message.MessageId,
                "❌ Рынок отклонён и удалён.",
                cancellationToken: ct);

            if (market?.CreatorUserId != null)
            {
                try
                {
                    await _botClient.SendTextMessageAsync(
                        market.CreatorUserId.Value,
                        $"❌ Ваш рынок «{market.Title}» отклонён.",
                        cancellationToken: ct);
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            await _botClient.EditMessageTextAsync(
                query.Message!.Chat.Id,
                query.Message.MessageId,
                $"❌ Ошибка: {ex.Message}",
                cancellationToken: ct);
        }
    }

    private async Task HandleCreateMarketStep(Message message, AdminCreateMarketState state, CancellationToken ct)
    {
        var userId = message.From!.Id;

        switch (state.Step)
        {
            case 1:
                state.Title = message.Text!;
                state.Step = 2;
                await _botClient.SendTextMessageAsync(
                    message.Chat.Id,
                    "Шаг 2/4: Введи описание рынка:",
                    cancellationToken: ct);
                break;

            case 2:
                state.Description = message.Text!;
                state.Step = 3;
                await _botClient.SendTextMessageAsync(
                    message.Chat.Id,
                    "Шаг 3/4: Введи дату резолюции (формат: dd.MM.yyyy)\nПример: 01.12.2025",
                    cancellationToken: ct);
                break;

            case 3:
                if (!DateTime.TryParseExact(message.Text, "dd.MM.yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var date))
                {
                    await _botClient.SendTextMessageAsync(
                        message.Chat.Id,
                        "❌ Неверный формат даты. Введи в формате dd.MM.yyyy:",
                        cancellationToken: ct);
                    return;
                }
                state.ResolutionDate = date;
                state.Step = 4;
                await _botClient.SendTextMessageAsync(
                    message.Chat.Id,
                    "Шаг 4/4: Введи варианты исходов через запятую\nПример: YES,NO\nИли: Команда А,Команда Б,Ничья",
                    cancellationToken: ct);
                break;

            case 4:
                var outcomes = message.Text!.Split(',').Select(o => o.Trim()).ToList();
                if (outcomes.Count < 2)
                {
                    await _botClient.SendTextMessageAsync(
                        message.Chat.Id,
                        "❌ Минимум 2 исхода. Попробуй снова:",
                        cancellationToken: ct);
                    return;
                }

                var market = await _marketService.CreateMarketAsync(
                    state.Title!,
                    state.Description!,
                    state.ResolutionDate,
                    outcomes);

                _createStates.Remove(userId);

                await _botClient.SendTextMessageAsync(
                    message.Chat.Id,
                    $"✅ Рынок создан!\n\n{market.Title}\nИсходы: {string.Join(", ", outcomes)}\nДата: {market.ResolutionDate:dd.MM.yyyy}",
                    cancellationToken: ct);
                break;
        }
    }

    public async Task HandleDepositCommand(Message message, CancellationToken ct)
    {
        if (!IsAdmin(message.From!.Id)) return;

        var parts = message.Text!.Split(' ');
        if (parts.Length != 3 ||
            !long.TryParse(parts[1], out var targetUserId) ||
            !decimal.TryParse(parts[2], System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var amount))
        {
            await _botClient.SendTextMessageAsync(
                message.Chat.Id,
                "❌ Неверный формат. Используй: /deposit {telegramId} {сумма}",
                cancellationToken: ct);
            return;
        }

        try
        {
            await _userService.DepositAsync(targetUserId, amount);
            await _botClient.SendTextMessageAsync(
                message.Chat.Id,
                $"✅ Баланс пользователя {targetUserId} пополнен на ${amount:F2}",
                cancellationToken: ct);
        }
        catch (Exception ex)
        {
            await _botClient.SendTextMessageAsync(
                message.Chat.Id,
                $"❌ Ошибка: {ex.Message}",
                cancellationToken: ct);
        }
    }
}

public class AdminCreateMarketState
{
    public int Step { get; set; } = 1;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime ResolutionDate { get; set; }
}