using AlphaOutcomeBot.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IBettingService _bettingService;

    public UsersController(IUserService userService, IBettingService bettingService)
    {
        _userService = userService;
        _bettingService = bettingService;
    }

    [HttpGet("{id}/balance")]
    public async Task<IActionResult> GetBalance(long id)
    {
        try
        {
            var balance = await _userService.GetBalanceAsync(id);
            return Ok(new { balance });
        }
        catch (Exception ex)
        {
            return NotFound(ex.Message);
        }
    }
    [HttpGet("{id}/markets")]
    public async Task<IActionResult> GetUserMarkets(long id)
    {
        var bets = await _bettingService.GetBetsByUserIdAsync(id);
        var marketIds = bets.Select(b => b.MarketId).Distinct().ToList();
        return Ok(marketIds);
    }

    [HttpPost("{id}/deposit")]
    public async Task<IActionResult> Deposit(long id, [FromBody] DepositRequest request)
    {
        try
        {
            await _userService.DepositAsync(id, request.Amount);
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id}/bets")]
    public async Task<IActionResult> GetBets(long id)
    {
        var bets = await _bettingService.GetBetsByUserIdAsync(id);
        return Ok(bets);
    }
    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        var user = await _userService.GetOrCreateUserAsync(
            request.TelegramId,
            request.Username,
            request.FirstName);
        return Ok(user);
    }

    public record CreateUserRequest(long TelegramId, string Username, string FirstName);
}

public record DepositRequest(decimal Amount);