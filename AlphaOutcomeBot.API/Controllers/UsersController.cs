using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IBettingService _bettingService;
    private readonly IUnitOfWork _uow;

    public UsersController(IUserService userService, IBettingService bettingService, IUnitOfWork uow)
    {
        _userService = userService;
        _bettingService = bettingService;
        _uow = uow;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(long id)
    {
        var user = await _uow.Users.GetByIdAsync(id);
        if (user is null)
        {
            await _userService.GetBalanceAsync(id);
            user = await _uow.Users.GetByIdAsync(id);
        }
        return Ok(new
        {
            id = user!.Id,
            username = user.Username,
            firstName = user.FirstName,
            balance = user.Balance
        });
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
        if (request.Amount <= 0 || request.Amount > 1_000_000)
            return BadRequest(new { error = "Amount must be between 0.01 and 1,000,000" });

        try
        {
            await _userService.DepositAsync(id, request.Amount);
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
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

    [HttpGet("{id}/positions")]
    public async Task<IActionResult> GetPositions(long id)
    {
        var positions = await _uow.UserPositions.GetByUserAsync(id);
        return Ok(positions);
    }

    [HttpGet("{id}/transactions")]
    public async Task<IActionResult> GetTransactions(long id)
    {
        var transactions = await _uow.Transactions.GetByUserIdAsync(id);
        return Ok(transactions.OrderByDescending(t => t.CreatedAt));
    }

    public record CreateUserRequest(long TelegramId, string Username, string FirstName);
}

public record DepositRequest(decimal Amount);
