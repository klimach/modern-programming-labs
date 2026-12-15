using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using OnlineStore.Application.Notifications;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Repositories;
using OnlineStore.Application.Statistics;
using OnlineStore.Infrastructure.Notifications;
using OnlineStore.Infrastructure.Persistence;
using OnlineStore.Infrastructure.Repositories;

namespace OnlineStore.Infrastructure;

// Shared composition root for the console app and the API: the only place that knows
// which implementation stands behind each abstraction.
public static class DependencyInjection
{
    public static IServiceCollection AddOnlineStore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(typeof(IRepository<>), typeof(InMemoryRepository<>));
        services.TryAddSingleton<IOrderRepository, InMemoryOrderRepository>();
        services.TryAddSingleton(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<OrderService>>();
            return new OrderService(message => logger.LogInformation("{Message}", message));
        });
        services.AddSingleton<OrderStatisticsService>();
        services.AddTransient<OrderApplicationService>();

        var channel = configuration["Notifications:Channel"] ?? "Console";

        switch (channel)
        {
            case "Console":
                services.AddSingleton<INotificationService, ConsoleNotificationService>();
                break;
            case "InMemory":
                services.AddSingleton<INotificationService, InMemoryNotificationService>();
                break;
            default:
                throw new InvalidOperationException($"Unknown notification channel '{channel}'.");
        }

        return services;
    }

    // Call before AddOnlineStore: orders are then stored in SQLite instead of memory.
    public static IServiceCollection AddOnlineStoreDatabase(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<OnlineStoreDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IOrderRepository, EfOrderRepository>();

        return services;
    }
}
