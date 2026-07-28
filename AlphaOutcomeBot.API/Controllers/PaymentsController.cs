using Microsoft.AspNetCore.Mvc;
using Telegram.Bot;

namespace AlphaOutcomeBot.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly ITelegramBotClient _botClient;
    private readonly IConfiguration _configuration;

    public PaymentsController(ITelegramBotClient botClient, IConfiguration configuration)
    {
        _botClient = botClient;
        _configuration = configuration;
    }

    [HttpPost("stars-invoice")]
    public async Task<IActionResult> CreateStarsInvoice([FromBody] StarsInvoiceRequest request)
    {
        if (request.StarsAmount < 1 || request.StarsAmount > 2500)
            return BadRequest(new { error = "Stars amount must be between 1 and 2500" });

        try
        {
            var usdAmount = request.StarsAmount * 0.02m;
            var title = $"Пополнение баланса";
            var description = $"Пополнение на ${usdAmount:F2} ({request.StarsAmount} Stars)";
            var payload = $"{request.UserId}:{request.StarsAmount}";

            var url = await _botClient.CreateInvoiceLinkAsync(
                title: title,
                description: description,
                payload: payload,
                providerToken: "",
                currency: "XTR",
                prices: new[]
                {
                    new Telegram.Bot.Types.Payments.LabeledPrice("Stars", request.StarsAmount)
                });

            return Ok(new { url });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}

public record StarsInvoiceRequest(long UserId, int StarsAmount);
