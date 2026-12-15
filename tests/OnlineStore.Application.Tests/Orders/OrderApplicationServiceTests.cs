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
    private readonly InMemoryRepository<Customer> _customers = new();
    private readonly InMemoryRepository<Product> _products = new();
    private readonly InMemoryNotificationService _notifications = new();
    private readonly RecordingLogger _logger = new();
    private readonly OrderApplicationService _service;

    public OrderApplicationServiceTests()
    {
        _service = new OrderApplicationService(
            new InMemoryOrderRepository(_orders), _customers, _products, new OrderService(), _notifications, _logger);
    }

    [Fact]
    public async Task PayOrderAsync_NotifiesCustomerAndLogsInformation()
    {
        var order = AddOrder();

        await _service.PayOrderAsync(order.Id, new CardPayment(CardNumber));

        Assert.Equal(OrderStatus.Paid, order.Status);
        var notification = Assert.Single(_notifications.Sent);
        Assert.Equal("maksym@example.com", notification.Recipient);
        Assert.Equal([LogLevel.Information, LogLevel.Information], _logger.Levels);
    }

    [Fact]
    public async Task PayOrderAsync_WhenCancelled_LogsWarningAndDoesNotNotify()
    {
        var order = AddOrder();
        order.Cancel();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.PayOrderAsync(order.Id, new CardPayment(CardNumber)));

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Empty(_notifications.Sent);
        Assert.Contains(LogLevel.Warning, _logger.Levels);
    }

    [Fact]
    public async Task PayOrderAsync_WhenOrderIsMissing_ThrowsKeyNotFoundException()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.PayOrderAsync(Guid.NewGuid(), new CardPayment(CardNumber)));
        Assert.Empty(_notifications.Sent);
    }

    [Fact]
    public async Task CreateOrderAsync_AddsOrderWithCatalogProducts()
    {
        _customers.Add(_customer);
        var mouse = new Product("Mouse", 800m);
        _products.Add(mouse);

        var order = await _service.CreateOrderAsync(_customer.Id, [new OrderLine(mouse.Id, 2)]);

        Assert.Same(order, await _service.GetOrderAsync(order.Id));
        Assert.Equal(1600m, order.TotalAmount);
    }

    [Fact]
    public async Task CreateOrderAsync_WithUnknownProduct_ThrowsAndDoesNotSave()
    {
        _customers.Add(_customer);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateOrderAsync(_customer.Id, [new OrderLine(Guid.NewGuid(), 1)]));

        Assert.Empty(await _service.GetOrdersAsync());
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
