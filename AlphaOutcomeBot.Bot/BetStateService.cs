namespace AlphaOutcomeBot.Bot;

public class BetStateService
{
    private readonly Dictionary<long, (Guid MarketId, Guid OutcomeId)> _pendingBets = new();
    private readonly Dictionary<string, (Guid MarketId, Guid OutcomeId)> _callbackMap = new();

    public void Set(long userId, Guid marketId, Guid outcomeId)
        => _pendingBets[userId] = (marketId, outcomeId);

    public bool TryGet(long userId, out (Guid MarketId, Guid OutcomeId) pending)
        => _pendingBets.TryGetValue(userId, out pending);

    public void Remove(long userId)
        => _pendingBets.Remove(userId);

    // короткий ключ для кнопок
    public string StoreCallback(Guid marketId, Guid outcomeId)
    {
        var key = Guid.NewGuid().ToString("N")[..8]; // 8 символов
        _callbackMap[key] = (marketId, outcomeId);
        return key;
    }

    public bool TryGetCallback(string key, out (Guid MarketId, Guid OutcomeId) value)
        => _callbackMap.TryGetValue(key, out value);

    private readonly Dictionary<string, (Guid MarketId, Guid OutcomeId)> _adminCallbackMap = new();

    public string StoreAdminCallback(Guid marketId, Guid outcomeId)
    {
        var key = Guid.NewGuid().ToString("N")[..8];
        _adminCallbackMap[key] = (marketId, outcomeId);
        return key;
    }

    public bool TryGetAdminCallback(string key, out (Guid MarketId, Guid OutcomeId) value)
        => _adminCallbackMap.TryGetValue(key, out value);
}