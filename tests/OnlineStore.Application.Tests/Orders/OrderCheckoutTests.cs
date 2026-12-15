using OnlineStore.Application.Orders;
using OnlineStore.Application.Payments;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Application.Tests.Orders;

public class OrderCheckoutTests
{
    private readonly Customer _customer = new() { Name = "Iryna Bondar", Email = "iryna@example.com" };
    private readonly Product _keyboard = new("Keyboard", 2200m);
    private readonly Product _mouse = new("Mouse", 800m);
    private readonly FakePaymentMethod _payment = new();
    private readonly OrderService _service = new();

    [Fact]
    public void TotalAmount_WithTwoProducts_IsSumOfItems()
    {
        // Arrange
        var order = new Order(_customer);

        // Act
        _service.AddItem(order, _keyboard, 1);
        _service.AddItem(order, _mouse, 2);

        // Assert
        Assert.Equal(3800m, order.TotalAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithNonPositiveQuantity_ThrowsAndKeepsItems(int quantity)
    {
        // Arrange
        var order = CreateOrder();

        // Act
        var exception = Record.Exception(() => _service.AddItem(order, _keyboard, quantity));

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
        Assert.Single(order.Items);
    }

    [Fact]
    public void Pay_CreatedOrder_MovesToPaidAndChargesTotal()
    {
        // Arrange
        var order = CreateOrder();

        // Act
        var receipt = _service.Pay(order, _payment);

        // Assert
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(receipt, order.Payment);
        Assert.Equal([800m], _payment.ChargedAmounts);
    }

    [Fact]
    public void Pay_Twice_ThrowsAndDoesNotChargeAgain()
    {
        // Arrange
        var order = CreateOrder();
        var firstReceipt = _service.Pay(order, _payment);

        // Act
        var exception = Record.Exception(() => _service.Pay(order, _payment));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(firstReceipt, order.Payment);
        Assert.Single(_payment.ChargedAmounts);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void OrderPaid_IsRaisedOnlyAfterSuccessfulPayment(bool orderIsCancelled, int expectedEvents)
    {
        // Arrange
        var order = CreateOrder();
        if (orderIsCancelled)
        {
            _service.Cancel(order);
        }

        var raisedEvents = 0;
        _service.OrderPaid += (_, _) => raisedEvents++;

        // Act
        Record.Exception(() => _service.Pay(order, _payment));

        // Assert
        Assert.Equal(expectedEvents, raisedEvents);
        Assert.Equal(expectedEvents, _payment.ChargedAmounts.Count);
    }

    private Order CreateOrder()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        return order;
    }

    private sealed class FakePaymentMethod : IPaymentMethod
    {
        public List<decimal> ChargedAmounts { get; } = [];

        public string Name => "Fake payment";

        public PaymentReceipt Pay(decimal amount)
        {
            ChargedAmounts.Add(amount);

            return new PaymentReceipt($"FAKE-{ChargedAmounts.Count}", Name, amount);
        }
    }
}
