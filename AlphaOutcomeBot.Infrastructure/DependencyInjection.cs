using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Core.Interfaces.Services;
using AlphaOutcomeBot.Core.Services;
using AlphaOutcomeBot.Infrastructure.Data;
using AlphaOutcomeBot.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AlphaOutcomeBot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Default")));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IMarketRepository, MarketRepository>();
        services.AddScoped<IOutcomeRepository, OutcomeRepository>();
        services.AddScoped<IBetRepository, BetRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IUserPositionRepository, UserPositionRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IMarketService, MarketService>();
        services.AddScoped<IBettingService, BettingService>();
        services.AddScoped<IResolutionService, ResolutionService>();
        services.AddScoped<IAMMService, AMMService>();
        services.AddScoped<SeedService>();

        services.AddHttpClient<IOracleService, CryptoOracleService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        return services;
    }
}