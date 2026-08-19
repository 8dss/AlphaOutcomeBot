using AlphaOutcomeBot.API.Middleware;
using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Core.Services;
using AlphaOutcomeBot.Shared.Enums;
using Microsoft.AspNetCore.Mvc;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MarketsController : ControllerBase
{
    private readonly IMarketService _marketService;
    private readonly IResolutionService _resolutionService;
    private readonly IOracleService _oracleService;

    public MarketsController(IMarketService marketService, IResolutionService resolutionService, IOracleService oracleService)
    {
        _marketService = marketService;
        _resolutionService = resolutionService;
        _oracleService = oracleService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] MarketStatus? status)
    {
        var markets = await _marketService.GetMarketsAsync(status);
        return Ok(markets);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _marketService.GetCategoriesAsync();
        return Ok(categories);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var market = await _marketService.GetMarketByIdAsync(id);
        if (market is null) return NotFound();
        return Ok(market);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMarketRequest request)
    {
        var market = await _marketService.CreateMarketAsync(
            request.Title,
            request.Description,
            request.ResolutionDate,
            request.OutcomeNames);

        return Ok(market);
    }

    [HttpPost("oracle")]
    public async Task<IActionResult> CreateOracle([FromBody] CreateOracleMarketRequest request)
    {
        var userId = HttpContext.Items["UserId"] as long?;
        var market = await _marketService.CreateMarketWithOracleAsync(
            request.Title,
            request.Description,
            request.ResolutionDate,
            request.Category,
            userId,
            request.OracleConfig);
        return Ok(market);
    }

    [HttpPost("structured")]
    public async Task<IActionResult> CreateStructured([FromBody] CreateStructuredMarketRequest request)
    {
        var userId = HttpContext.Items["UserId"] as long?;
        Market market;
        if (request.Category == "Crypto")
        {
            market = await _marketService.CreateCryptoMarketAsync(
                request.AssetId!, request.Condition!, request.Value, request.ResolutionDate, userId);
        }
        else if (request.Category == "Sports")
        {
            market = await _marketService.CreateSportMarketAsync(
                request.HomeTeam!, request.AwayTeam!, request.ResolutionDate, userId);
        }
        else
        {
            return BadRequest(new { error = "Неизвестная категория" });
        }

        return Ok(market);
    }

    [HttpGet("assets")]
    public IActionResult GetAssets()
    {
        return Ok(CryptoOracleService.Assets.Select(a => new { id = a.Key, symbol = a.Value }));
    }

    [HttpGet("{id}/chart")]
    public async Task<IActionResult> GetChart(Guid id, [FromQuery] string period = "24h")
    {
        var market = await _marketService.GetMarketByIdAsync(id);
        if (market is null) return NotFound();

        OracleConfig? cfg = null;
        if (!string.IsNullOrEmpty(market.OracleConfig))
        {
            try { cfg = System.Text.Json.JsonSerializer.Deserialize<OracleConfig>(market.OracleConfig, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch { }
        }
        if (cfg?.Type != "crypto_price" || string.IsNullOrEmpty(cfg.CoinId))
            return Ok(new { symbol = (string?)null, points = Array.Empty<object>() });

        var points = await _oracleService.GetChartAsync(cfg.CoinId, period);
        var current = await _oracleService.GetCurrentPriceAsync(cfg.CoinId);
        return Ok(new
        {
            symbol = CryptoOracleService.Assets.TryGetValue(cfg.CoinId, out var s) ? s : cfg.CoinId,
            coinName = cfg.CoinId,
            targetPrice = cfg.TargetPrice,
            condition = cfg.Condition,
            currentPrice = current,
            points
        });
    }

    [HttpGet("{id}/price")]
    public async Task<IActionResult> GetCurrentPrice(Guid id)
    {
        var market = await _marketService.GetMarketByIdAsync(id);
        if (market is null) return NotFound();

        OracleConfig? cfg = null;
        if (!string.IsNullOrEmpty(market.OracleConfig))
        {
            try { cfg = System.Text.Json.JsonSerializer.Deserialize<OracleConfig>(market.OracleConfig, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }); } catch { }
        }
        if (cfg?.Type != "crypto_price") return Ok(new { price = (decimal?)null });

        var price = await _oracleService.GetCurrentPriceAsync(cfg.CoinId);
        return Ok(new { price });
    }

    [HttpPost("{id}/approve")]
    public async Task<IActionResult> Approve(Guid id)
    {
        await _marketService.ApproveMarketAsync(id);
        return Ok();
    }

    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(Guid id)
    {
        await _marketService.RejectMarketAsync(id);
        return Ok();
    }

    [HttpPost("{id}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] ResolveMarketRequest request)
    {
        await _resolutionService.ResolveMarketAsync(id, request.WinningOutcomeId);
        return Ok();
    }
}

public record CreateMarketRequest(
    string Title,
    string Description,
    DateTime ResolutionDate,
    List<string> OutcomeNames);

public record CreateOracleMarketRequest(
    string Title,
    string Description,
    DateTime ResolutionDate,
    string Category,
    string OracleConfig);

public record CreateStructuredMarketRequest(
    string Category,
    string? AssetId,
    string? Condition,
    decimal Value,
    DateTime ResolutionDate,
    string? HomeTeam,
    string? AwayTeam);

public record ResolveMarketRequest(Guid WinningOutcomeId);