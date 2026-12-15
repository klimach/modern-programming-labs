using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Application.Notifications;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Infrastructure.Notifications;
using OnlineStore.Infrastructure.Payments;

namespace OnlineStore.App.Demos;

public static class ApplicationServiceDemo
{
    private const string CardNumber = "4111111111111111";

    public static async Task RunAsync(IServiceProvider services)
    {
        var orders = services.GetRequiredService<IRepository<Order>>().GetAll();
        var notifications = services.GetRequiredService<INotificationService>();
        var applicationService = services.GetRequiredService<OrderApplicationService>();

        Console.WriteLine();
        Console.WriteLine($"Order application service (notifications: {notifications.GetType().Name}):");

        var createdOrder = orders.First(order => order.Status == OrderStatus.Created);
        var cancelledOrder = orders.First(order => order.Status == OrderStatus.Cancelled);

        await PayAsync(applicationService, createdOrder);
        await PayAsync(applicationService, cancelledOrder);

        if (notifications is InMemoryNotificationService inMemory)
        {
            foreach (var notification in inMemory.Sent)
            {
                Console.WriteLine($"  Stored notification to {notification.Recipient}: {notification.Message}");
            }
        }
    }

    private static async Task PayAsync(OrderApplicationService applicationService, Order order)
    {
        try
        {
            await applicationService.PayOrderAsync(order.Id, new CardPayment(CardNumber));
            Console.WriteLine($"  Order {order.Id}: {order.Status}");
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"  Order {order.Id}: payment failed - {exception.Message}");
        }
    }
}
