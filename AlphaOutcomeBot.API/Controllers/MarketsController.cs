using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Shared.Enums;
using Microsoft.AspNetCore.Mvc;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MarketsController : ControllerBase
{
    private readonly IMarketService _marketService;
    private readonly IResolutionService _resolutionService;

    public MarketsController(IMarketService marketService, IResolutionService resolutionService)
    {
        _marketService = marketService;
        _resolutionService = resolutionService;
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

public record ResolveMarketRequest(Guid WinningOutcomeId);