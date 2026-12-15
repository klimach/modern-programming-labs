using OnlineStore.Application.Orders;

namespace OnlineStore.Infrastructure.Events;

public sealed class NotificationService(Action<string> send)
{
    public void Handle(object? sender, OrderPaidEventArgs e) =>
        send($"Dear {e.Order.Customer.Name}, your order for {e.Receipt.Amount:0.00} UAH is paid. We will ship it soon.");
}
