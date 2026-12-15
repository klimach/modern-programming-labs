using OnlineStore.Application.Orders;
using OnlineStore.Application.Payments;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.ValueObjects;
using OnlineStore.Infrastructure.Events;
using OnlineStore.Infrastructure.Payments;

namespace OnlineStore.Application.Tests.Orders;

public class OrderServiceTests
{
    private const string CardNumber = "4111111111111111";

    private readonly Customer _customer = new() { Name = "Oleksandr Klimach", Email = "oleksandr@example.com" };
    private readonly Product _mouse = new("Mouse", 800m);
    private readonly List<string> _log = [];
    private readonly OrderService _service;

    public OrderServiceTests()
    {
        _service = new OrderService(_log.Add);
    }

    [Fact]
    public void Pay_RaisesOrderPaidOnceWithReceipt()
    {
        var order = CreateOrder();
        var raised = new List<OrderPaidEventArgs>();
        _service.OrderPaid += (_, e) => raised.Add(e);

        var receipt = _service.Pay(order, new CardPayment(CardNumber));

        var paid = Assert.Single(raised);
        Assert.Same(order, paid.Order);
        Assert.Equal(receipt, paid.Receipt);
    }

    [Fact]
    public void Pay_WhenPaymentFails_DoesNotRaiseOrderPaid()
    {
        var order = CreateOrder();
        _service.Pay(order, new CardPayment(CardNumber));
        var raisedCount = 0;
        _service.OrderPaid += (_, _) => raisedCount++;

        Assert.Throws<InvalidOperationException>(() => _service.Pay(order, new CardPayment(CardNumber)));

        Assert.Equal(0, raisedCount);
    }

    [Fact]
    public void Pay_WhenPaymentMethodFails_KeepsOrderUnpaidAndDoesNotRaiseOrderPaid()
    {
        var order = CreateOrder();
        var raisedCount = 0;
        _service.OrderPaid += (_, _) => raisedCount++;

        Assert.Throws<InvalidOperationException>(() => _service.Pay(order, new FailingPaymentMethod()));

        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Null(order.Payment);
        Assert.Equal(0, raisedCount);
    }

    [Fact]
    public void Pay_NotifiesAllSubscribers()
    {
        var notifications = new List<string>();
        var logs = new List<string>();
        _service.OrderPaid += new NotificationService(notifications.Add).Handle;
        _service.OrderPaid += new LoggingService(logs.Add).Handle;

        _service.Pay(CreateOrder(), new CardPayment(CardNumber));

        Assert.Single(notifications);
        Assert.Single(logs);
    }

    [Fact]
    public void Operations_WriteToLogger()
    {
        var order = new Order(_customer);

        _service.AddItem(order, _mouse, 2);
        _service.Cancel(order);

        Assert.Equal(2, _log.Count);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    private Order CreateOrder()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        return order;
    }

    private sealed class FailingPaymentMethod : IPaymentMethod
    {
        public string Name => "Declined card";

        public PaymentReceipt Pay(decimal amount) => throw new InvalidOperationException("Payment was declined.");
    }
}
