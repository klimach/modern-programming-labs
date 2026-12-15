using OnlineStore.Application.Orders;

namespace OnlineStore.Infrastructure.Events;

public sealed class LoggingService(Action<string> log)
{
    public void Handle(object? sender, OrderPaidEventArgs e) =>
        log($"OrderPaid: order={e.Order.Id}, amount={e.Receipt.Amount:0.00}, transaction={e.Receipt.TransactionId}");
}
