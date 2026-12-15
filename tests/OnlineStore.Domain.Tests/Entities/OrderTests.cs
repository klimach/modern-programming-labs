using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.Exceptions;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Domain.Tests.Entities;

public class OrderTests
{
    private readonly Customer _customer = new()
    {
        Name = "Oleksandr Klimach",
        Email = "oleksandr@example.com",
        Address = new Address("Poltava", "Shevchenka", "12", "36000")
    };
    private readonly Product _laptop = new("Laptop", 45000m);
    private readonly Product _mouse = new("Mouse", 800m);

    [Fact]
    public void Constructor_CreatesEmptyOrderWithCreatedStatus()
    {
        var order = new Order(_customer);

        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Empty(order.Items);
        Assert.Equal(0m, order.TotalAmount);
        Assert.Null(order.Payment);
    }

    [Fact]
    public void AddItem_WithNewProduct_AddsItemAndUpdatesTotal()
    {
        var order = new Order(_customer);

        order.AddItem(_laptop, 1);
        order.AddItem(_mouse, 2);

        Assert.Equal(2, order.Items.Count);
        Assert.Equal(46600m, order.TotalAmount);
    }

    [Fact]
    public void AddItem_WithSameProduct_IncreasesQuantity()
    {
        var order = new Order(_customer);

        order.AddItem(_mouse, 1);
        order.AddItem(_mouse, 2);

        var item = Assert.Single(order.Items);
        Assert.Equal(3, item.Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithNonPositiveQuantity_ThrowsArgumentOutOfRangeException(int quantity)
    {
        var order = new Order(_customer);

        Assert.Throws<ArgumentOutOfRangeException>(() => order.AddItem(_mouse, quantity));
        Assert.Empty(order.Items);
    }

    [Fact]
    public void AddItem_KeepsPriceAtTheMomentOfAdding()
    {
        var order = new Order(_customer);
        order.AddItem(_laptop, 1);

        _laptop.ChangePrice(42000m);

        var item = Assert.Single(order.Items);
        Assert.Equal(45000m, item.UnitPrice);
        Assert.Equal(45000m, order.TotalAmount);
    }

    [Fact]
    public void RemoveItem_WithExistingProduct_RemovesItem()
    {
        var order = new Order(_customer);
        order.AddItem(_laptop, 1);
        order.AddItem(_mouse, 1);

        order.RemoveItem(_mouse.Id);

        var item = Assert.Single(order.Items);
        Assert.Equal(_laptop, item.Product);
    }

    [Fact]
    public void RemoveItem_WithMissingProduct_ThrowsArgumentException()
    {
        var order = new Order(_customer);

        Assert.Throws<ArgumentException>(() => order.RemoveItem(_mouse.Id));
    }

    [Fact]
    public void ChangeItemQuantity_WithPositiveQuantity_UpdatesQuantity()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        order.ChangeItemQuantity(_mouse.Id, 5);

        Assert.Equal(5, Assert.Single(order.Items).Quantity);
        Assert.Equal(4000m, order.TotalAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ChangeItemQuantity_WithNonPositiveQuantity_ThrowsArgumentOutOfRangeException(int quantity)
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => order.ChangeItemQuantity(_mouse.Id, quantity));
        Assert.Equal(1, Assert.Single(order.Items).Quantity);
    }

    [Fact]
    public void Items_CannotBeModifiedDirectly()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        var items = Assert.IsAssignableFrom<ICollection<OrderItem>>(order.Items);

        Assert.IsNotType<List<OrderItem>>(order.Items);
        Assert.Throws<NotSupportedException>(() => items.Clear());
        Assert.Single(order.Items);
    }

    [Fact]
    public void Pay_WithMatchingReceipt_MarksOrderAsPaid()
    {
        var order = CreateOrderWithMouse();
        var receipt = CreateReceipt(order.TotalAmount);

        order.Pay(receipt);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Same(receipt, order.Payment);
    }

    [Fact]
    public void Pay_WhenAlreadyPaid_ThrowsInvalidOperationException()
    {
        var order = CreateOrderWithMouse();
        order.Pay(CreateReceipt(order.TotalAmount));

        Assert.Throws<InvalidOperationException>(() => order.Pay(CreateReceipt(order.TotalAmount)));
    }

    [Fact]
    public void Pay_WhenCancelled_ThrowsInvalidOperationException()
    {
        var order = CreateOrderWithMouse();
        order.Cancel();

        Assert.Throws<InvalidOperationException>(() => order.Pay(CreateReceipt(order.TotalAmount)));
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Pay_WhenEmpty_ThrowsInvalidOperationException()
    {
        var order = new Order(_customer);

        Assert.Throws<InvalidOperationException>(() => order.Pay(CreateReceipt(100m)));
    }

    [Fact]
    public void Pay_WithAmountDifferentFromTotal_ThrowsDomainRuleViolationException()
    {
        var order = CreateOrderWithMouse();

        Assert.Throws<DomainRuleViolationException>(() => order.Pay(CreateReceipt(order.TotalAmount - 1)));
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void Pay_WithAmountDifferentFromTotal_KeepsOrderUnpaid()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        var exception = Assert.Throws<DomainRuleViolationException>(() => order.Pay(CreateReceipt(1m)));

        Assert.Equal(DomainRules.PaymentMatchesOrderTotal, exception.Rule);
        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.Null(order.Payment);
    }

    [Fact]
    public void ModifyingItems_WhenPaid_ThrowsInvalidOperationException()
    {
        var order = CreateOrderWithMouse();
        order.Pay(CreateReceipt(order.TotalAmount));

        Assert.Throws<InvalidOperationException>(() => order.AddItem(_laptop, 1));
        Assert.Throws<InvalidOperationException>(() => order.RemoveItem(_mouse.Id));
        Assert.Throws<InvalidOperationException>(() => order.ChangeItemQuantity(_mouse.Id, 2));
    }

    [Fact]
    public void Cancel_WhenCreated_MarksOrderAsCancelled()
    {
        var order = CreateOrderWithMouse();

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_WhenPaid_ThrowsInvalidOperationException()
    {
        var order = CreateOrderWithMouse();
        order.Pay(CreateReceipt(order.TotalAmount));

        Assert.Throws<InvalidOperationException>(order.Cancel);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ThrowsInvalidOperationException()
    {
        var order = CreateOrderWithMouse();
        order.Cancel();

        Assert.Throws<InvalidOperationException>(order.Cancel);
    }

    [Fact]
    public void Ship_WhenPaid_MarksOrderAsShipped()
    {
        var order = CreatePaidOrder();

        order.Ship();

        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void Ship_WhenNotPaid_ThrowsInvalidOperationException()
    {
        var order = CreateOrderWithMouse();

        Assert.Throws<InvalidOperationException>(order.Ship);
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void Ship_WhenCustomerHasNoAddress_ThrowsDomainRuleViolationException()
    {
        var customer = new Customer { Name = "Oleksandr Klimach", Email = "oleksandr@example.com" };
        var order = new Order(customer);
        order.AddItem(_mouse, 1);
        order.Pay(CreateReceipt(order.TotalAmount));

        Assert.Throws<DomainRuleViolationException>(order.Ship);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void Deliver_WhenShipped_MarksOrderAsDelivered()
    {
        var order = CreatePaidOrder();
        order.Ship();

        order.Deliver();

        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public void Deliver_WhenNotShipped_ThrowsInvalidOperationException()
    {
        var order = CreatePaidOrder();

        Assert.Throws<InvalidOperationException>(order.Deliver);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void Pay_WhenShipped_ThrowsInvalidOperationException()
    {
        var order = CreatePaidOrder();
        order.Ship();

        Assert.Throws<InvalidOperationException>(() => order.Pay(CreateReceipt(order.TotalAmount)));
    }

    [Fact]
    public void Cancel_WhenShippedOrDelivered_ThrowsInvalidOperationException()
    {
        var shipped = CreatePaidOrder();
        shipped.Ship();
        var delivered = CreatePaidOrder();
        delivered.Ship();
        delivered.Deliver();

        Assert.Throws<InvalidOperationException>(shipped.Cancel);
        Assert.Throws<InvalidOperationException>(delivered.Cancel);
    }

    [Theory]
    [InlineData(OrderStatus.Created, "Order is created and awaiting payment")]
    [InlineData(OrderStatus.Paid, "Order is paid and being prepared for shipment")]
    [InlineData(OrderStatus.Shipped, "Order is shipped and on its way to the customer")]
    [InlineData(OrderStatus.Delivered, "Order is delivered to the customer")]
    [InlineData(OrderStatus.Cancelled, "Order is cancelled")]
    public void GetStatusDescription_ReturnsDescriptionForStatus(OrderStatus status, string expected)
    {
        var order = CreateOrderWithStatus(status);

        Assert.Equal(status, order.Status);
        Assert.Equal(expected, order.GetStatusDescription());
    }

    [Theory]
    [InlineData(0, OrderCategory.Small)]
    [InlineData(499, OrderCategory.Small)]
    [InlineData(500, OrderCategory.Medium)]
    [InlineData(4999, OrderCategory.Medium)]
    [InlineData(5000, OrderCategory.Large)]
    [InlineData(45000, OrderCategory.Large)]
    public void GetOrderCategory_ReturnsCategoryByTotal(decimal total, OrderCategory expected)
    {
        var order = new Order(_customer);

        if (total > 0)
        {
            order.AddItem(new Product("Item", total), 1);
        }

        Assert.Equal(expected, order.GetOrderCategory());
    }

    [Theory]
    [InlineData(2000, true)]
    [InlineData(45000, true)]
    [InlineData(1999.99, false)]
    public void HasFreeDelivery_WhenPaid_DependsOnTotal(decimal total, bool expected)
    {
        var order = new Order(_customer);
        order.AddItem(new Product("Item", total), 1);
        order.Pay(CreateReceipt(order.TotalAmount));

        Assert.Equal(expected, order.HasFreeDelivery);
    }

    [Fact]
    public void HasFreeDelivery_WhenNotPaid_ReturnsFalse()
    {
        var order = new Order(_customer);
        order.AddItem(_laptop, 1);

        Assert.False(order.HasFreeDelivery);
    }

    private Order CreateOrderWithMouse()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);

        return order;
    }

    private Order CreatePaidOrder()
    {
        var order = CreateOrderWithMouse();
        order.Pay(CreateReceipt(order.TotalAmount));

        return order;
    }

    private Order CreateOrderWithStatus(OrderStatus status)
    {
        var order = CreateOrderWithMouse();

        if (status == OrderStatus.Cancelled)
        {
            order.Cancel();
            return order;
        }

        if (status >= OrderStatus.Paid)
        {
            order.Pay(CreateReceipt(order.TotalAmount));
        }

        if (status >= OrderStatus.Shipped)
        {
            order.Ship();
        }

        if (status >= OrderStatus.Delivered)
        {
            order.Deliver();
        }

        return order;
    }

    private static PaymentReceipt CreateReceipt(decimal amount) =>
        new("TEST-TRANSACTION", "Test payment", amount);

    [Fact]
    public void Restore_KeepsStoredStateAndPrices()
    {
        var receipt = CreateReceipt(1600m);

        var order = Order.Restore(Guid.NewGuid(), _customer, OrderStatus.Paid, [(_mouse, 2, 800m)], receipt);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(receipt, order.Payment);
        Assert.Equal(1600m, order.TotalAmount);
        Assert.Throws<InvalidOperationException>(() => order.AddItem(_laptop, 1));
    }

    [Fact]
    public void Restore_PaidOrderWithoutPayment_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Order.Restore(Guid.NewGuid(), _customer, OrderStatus.Paid, [(_mouse, 1, 800m)], payment: null));
    }
}
