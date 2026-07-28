using System.Threading.RateLimiting;
using AlphaOutcomeBot.API.Middleware;
using AlphaOutcomeBot.Bot;
using AlphaOutcomeBot.Bot.Handlers;
using AlphaOutcomeBot.Bot.Services;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Core.Services;
using AlphaOutcomeBot.Infrastructure;
using AlphaOutcomeBot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddInfrastructure(builder.Configuration);

var botToken = builder.Configuration["BotConfiguration:Token"];
if (string.IsNullOrEmpty(botToken))
    throw new InvalidOperationException("Bot token is not configured. Set it via: dotnet user-secrets set \"BotConfiguration:Token\" \"<token>\"");
builder.Services.AddSingleton<ITelegramBotClient>(new TelegramBotClient(botToken));

builder.Services.AddTransient<StartHandler>();
builder.Services.AddTransient<MarketsHandler>();
builder.Services.AddTransient<BetHandler>();
builder.Services.AddTransient<UpdateHandler>();
builder.Services.AddHostedService<BotService>();
builder.Services.AddSingleton<BetStateService>();
builder.Services.AddSingleton<AdminStateService>();
builder.Services.AddTransient<AdminHandler>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddHostedService<MarketResolutionBackgroundService>();
builder.Services.AddHostedService<TradingSimulationService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.WebHost.UseUrls($"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "5000"}");

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("AmmTrade", context =>
        RateLimitPartition.GetTokenBucketLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = 20,
                TokensPerPeriod = 10,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy("AmmRead", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseMiddleware<TelegramAuthMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var isPostgres = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DATABASE_URL"));
    if (isPostgres)
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();
    var seeder = scope.ServiceProvider.GetRequiredService<SeedService>();
    await seeder.SeedAsync();
}

app.Run();
