using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AlphaOutcomeBot.API.Middleware;

public class TelegramAuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly byte[] _secretKey;
    private readonly ILogger<TelegramAuthMiddleware> _logger;

    public TelegramAuthMiddleware(RequestDelegate next, IConfiguration configuration, ILogger<TelegramAuthMiddleware> logger)
    {
        _next = next;
        _logger = logger;
        var botToken = configuration["BotConfiguration:Token"]
            ?? throw new InvalidOperationException("Bot token not configured");
        _secretKey = HMACSHA256.HashData(Encoding.UTF8.GetBytes("WebAppData"), Encoding.UTF8.GetBytes(botToken));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        var initData = context.Request.Headers["Telegram-Init-Data"].FirstOrDefault();

        if (!string.IsNullOrEmpty(initData))
        {
            if (TryValidateInitData(initData, out var userId))
                context.Items["TelegramUserId"] = userId;
            else
                _logger.LogWarning("Invalid Telegram init data from {RemoteIp}", context.Connection.RemoteIpAddress);
        }

        await _next(context);
    }

    public static long GetUserId(HttpContext context)
    {
        return context.Items["TelegramUserId"] is long id ? id : 0;
    }

    private bool TryValidateInitData(string initData, out long userId)
    {
        userId = 0;
        try
        {
            var parsed = ParseQueryString(initData);
            if (!parsed.TryGetValue("hash", out var hash))
                return false;

            parsed.Remove("hash");

            var checkString = string.Join("\n", parsed
                .OrderBy(kv => kv.Key)
                .Select(kv => $"{kv.Key}={kv.Value}"));

            var computedHash = HMACSHA256.HashData(_secretKey, Encoding.UTF8.GetBytes(checkString));
            var computedHex = Convert.ToHexString(computedHash).ToLower();

            if (computedHex != hash.ToLower())
                return false;

            if (!parsed.TryGetValue("user", out var userJson))
                return false;

            using var doc = JsonDocument.Parse(userJson);
            userId = doc.RootElement.GetProperty("id").GetInt64();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to validate Telegram init data");
            return false;
        }
    }

    private static Dictionary<string, string> ParseQueryString(string query)
    {
        var dict = new Dictionary<string, string>();
        var pairs = query.Split('&');
        foreach (var pair in pairs)
        {
            var eq = pair.IndexOf('=');
            if (eq < 0) continue;
            var key = Uri.UnescapeDataString(pair[..eq]);
            var value = Uri.UnescapeDataString(pair[(eq + 1)..]);
            dict[key] = value;
        }
        return dict;
    }
}
