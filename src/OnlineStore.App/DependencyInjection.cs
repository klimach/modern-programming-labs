using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Application.Notifications;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Repositories;
using OnlineStore.Application.Statistics;
using OnlineStore.Infrastructure.Notifications;
using OnlineStore.Infrastructure.Repositories;

namespace OnlineStore.App;

// Composition root: the only place that knows which implementation stands behind each abstraction.
public static class DependencyInjection
{
    public static IServiceCollection AddOnlineStore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(typeof(IRepository<>), typeof(InMemoryRepository<>));
        services.AddSingleton(_ => new OrderService(message => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}")));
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
}
