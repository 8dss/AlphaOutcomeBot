using System.ComponentModel.DataAnnotations;
using AlphaOutcomeBot.API.Middleware;
using AlphaOutcomeBot.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/amm")]
public class AMMController : ControllerBase
{
    private readonly IAMMService _ammService;

    public AMMController(IAMMService ammService)
    {
        _ammService = ammService;
    }

    [EnableRateLimiting("AmmRead")]
    [HttpGet("prices/{marketId}")]
    public async Task<IActionResult> GetPrices(Guid marketId)
    {
        try
        {
            var prices = await _ammService.GetMarketPricesAsync(marketId);
            return Ok(prices);
        }
        catch (Exception ex)
        {
            return NotFound(ex.Message);
        }
    }

    [EnableRateLimiting("AmmTrade")]
    [HttpPost("buy")]
    public async Task<IActionResult> Buy([FromBody][Required] BuyRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.MaxCost <= 0)
            return BadRequest(new { error = "MaxCost must be positive" });

        try
        {
            var userId = TelegramAuthMiddleware.GetUserId(HttpContext);
            if (userId == 0) userId = request.UserId;
            var result = await _ammService.BuySharesAsync(
                userId, request.MarketId, request.OutcomeId, request.MaxCost);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [EnableRateLimiting("AmmTrade")]
    [HttpPost("sell")]
    public async Task<IActionResult> Sell([FromBody][Required] SellRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.Shares <= 0)
            return BadRequest(new { error = "Shares must be positive" });

        try
        {
            var userId = TelegramAuthMiddleware.GetUserId(HttpContext);
            if (userId == 0) userId = request.UserId;
            var result = await _ammService.SellSharesAsync(
                userId, request.MarketId, request.OutcomeId, request.Shares);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}

public record BuyRequest(long UserId, Guid MarketId, Guid OutcomeId, [Range(0.01, 1_000_000)] decimal MaxCost);
public record SellRequest(long UserId, Guid MarketId, Guid OutcomeId, [Range(0.01, 1_000_000_000)] decimal Shares);
