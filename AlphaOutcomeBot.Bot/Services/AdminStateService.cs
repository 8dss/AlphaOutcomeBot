namespace AlphaOutcomeBot.Bot.Services;

public class AdminStateService
{
    private readonly HashSet<long> _adminIds = new();

    public bool IsAdmin(long userId) => _adminIds.Contains(userId);

    public void SetAdmin(long userId) => _adminIds.Add(userId);

    public void RemoveAdmin(long userId) => _adminIds.Remove(userId);
}
