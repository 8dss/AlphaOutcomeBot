using AlphaOutcomeBot.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BetsController : ControllerBase
{
    private readonly IBettingService _bettingService;

    public BetsController(IBettingService bettingService)
    {
        _bettingService = bettingService;
    }

    [HttpPost]
    public async Task<IActionResult> PlaceBet([FromBody] PlaceBetRequest request)
    {
        try
        {
            var bet = await _bettingService.PlaceBetAsync(
                request.UserId,
                request.OutcomeId,
                request.Amount);

            return Ok(bet);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("odds/{outcomeId}")]
    public async Task<IActionResult> GetOdds(Guid outcomeId)
    {
        var odds = await _bettingService.GetOddsAsync(outcomeId);
        return Ok(new { odds, percentage = $"{odds * 100:F1}%" });
    }

    [HttpGet("payout")]
    public async Task<IActionResult> GetPotentialPayout(
        [FromQuery] Guid outcomeId,
        [FromQuery] decimal amount)
    {
        var payout = await _bettingService.CalculatePotentialPayoutAsync(outcomeId, amount);
        return Ok(new { potentialPayout = payout });
    }
}

public record PlaceBetRequest(long UserId, Guid OutcomeId, decimal Amount);