using Microsoft.Extensions.Logging;
using OnlineStore.Application.Orders;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Infrastructure.Notifications;
using OnlineStore.Infrastructure.Payments;
using OnlineStore.Infrastructure.Repositories;

namespace OnlineStore.Application.Tests.Orders;

public class OrderApplicationServiceTests
{
    private const string CardNumber = "4111111111111111";

    private readonly Customer _customer = new() { Name = "Maksym Tkachenko", Email = "maksym@example.com" };
    private readonly InMemoryRepository<Order> _orders = new();
    private readonly InMemoryNotificationService _notifications = new();
    private readonly RecordingLogger _logger = new();
    private readonly OrderApplicationService _service;

    public OrderApplicationServiceTests()
    {
        _service = new OrderApplicationService(_orders, new OrderService(), _notifications, _logger);
    }

    [Fact]
    public void PayOrder_NotifiesCustomerAndLogsInformation()
    {
        var order = AddOrder();

        _service.PayOrder(order.Id, new CardPayment(CardNumber));

        Assert.Equal(OrderStatus.Paid, order.Status);
        var notification = Assert.Single(_notifications.Sent);
        Assert.Equal("maksym@example.com", notification.Recipient);
        Assert.Equal([LogLevel.Information, LogLevel.Information], _logger.Levels);
    }

    [Fact]
    public void PayOrder_WhenCancelled_LogsWarningAndDoesNotNotify()
    {
        var order = AddOrder();
        order.Cancel();

        Assert.Throws<InvalidOperationException>(() => _service.PayOrder(order.Id, new CardPayment(CardNumber)));

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Empty(_notifications.Sent);
        Assert.Contains(LogLevel.Warning, _logger.Levels);
    }

    [Fact]
    public void PayOrder_WhenOrderIsMissing_ThrowsKeyNotFoundException()
    {
        Assert.Throws<KeyNotFoundException>(() => _service.PayOrder(Guid.NewGuid(), new CardPayment(CardNumber)));
        Assert.Empty(_notifications.Sent);
    }

    private Order AddOrder()
    {
        var order = new Order(_customer);
        order.AddItem(new Product("Webcam", 1900m), 1);
        _orders.Add(order);

        return order;
    }

    private sealed class RecordingLogger : ILogger<OrderApplicationService>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Levels.Add(logLevel);
    }
}
