using AlphaOutcomeBot.Bot;
using AlphaOutcomeBot.Bot.Handlers;
using AlphaOutcomeBot.Bot.Services;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Infrastructure;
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

// бот
builder.Services.AddSingleton<ITelegramBotClient>(new TelegramBotClient(
    builder.Configuration["BotConfiguration:Token"]!));

builder.Services.AddTransient<StartHandler>();
builder.Services.AddTransient<MarketsHandler>();
builder.Services.AddTransient<BetHandler>();
builder.Services.AddTransient<UpdateHandler>();
builder.Services.AddHostedService<BotService>();
builder.Services.AddSingleton<BetStateService>();
builder.Services.AddTransient<AdminHandler>();
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();
app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();