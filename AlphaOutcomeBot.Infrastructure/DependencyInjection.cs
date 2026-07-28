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
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (!string.IsNullOrEmpty(databaseUrl))
        {
            var uri = new Uri(databaseUrl);
            var host = uri.Host;
            var port = uri.Port;
            var db = uri.AbsolutePath.TrimStart('/');
            var user = uri.UserInfo.Split(':')[0];
            var pass = uri.UserInfo.Split(':')[1];
            var connStr = $"Host={host};Port={port};Database={db};Username={user};Password={pass}";
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connStr));
        }
        else
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("Default")));
        }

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