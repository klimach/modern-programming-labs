using OnlineStore.Domain.Common;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.Exceptions;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Domain.Entities;

public sealed class Order : Entity
{
    private const decimal FreeDeliveryThreshold = 2000m;

    private readonly List<OrderItem> _items = [];

    public Customer Customer { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Created;
    public PaymentReceipt? Payment { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal TotalAmount => _items.Sum(item => item.Total);
    public bool HasFreeDelivery => this is { Status: OrderStatus.Paid, TotalAmount: >= FreeDeliveryThreshold };

    public Order(Customer customer)
        : this(Guid.CreateVersion7(), customer)
    {
    }

    private Order(Guid id, Customer customer)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(customer);

        Customer = customer;
    }

    // Rebuilds an order loaded from storage without replaying its history.
    public static Order Restore(
        Guid id,
        Customer customer,
        OrderStatus status,
        IEnumerable<(Product Product, int Quantity, decimal UnitPrice)> items,
        PaymentReceipt? payment)
    {
        ArgumentNullException.ThrowIfNull(items);

        var isPaid = status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered;

        if (isPaid != payment is not null)
        {
            throw new ArgumentException($"Order with status {status} must {(isPaid ? "" : "not ")}have a payment.", nameof(payment));
        }

        var order = new Order(id, customer) { Status = status, Payment = payment };

        foreach (var (product, quantity, unitPrice) in items)
        {
            order._items.Add(new OrderItem(product, quantity, unitPrice));
        }

        return order;
    }

    public void AddItem(Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(product);
        OrderItem.EnsureQuantityIsPositive(quantity);
        EnsureCanBeModified();

        var existingItem = _items.FirstOrDefault(item => item.Product == product);

        if (existingItem is not null)
        {
            existingItem.IncreaseQuantity(quantity);
            return;
        }

        _items.Add(new OrderItem(product, quantity));
    }

    public void RemoveItem(Guid productId)
    {
        EnsureCanBeModified();

        _items.Remove(GetItem(productId));
    }

    public void ChangeItemQuantity(Guid productId, int quantity)
    {
        OrderItem.EnsureQuantityIsPositive(quantity);
        EnsureCanBeModified();

        GetItem(productId).ChangeQuantity(quantity);
    }

    public void EnsureCanBePaid()
    {
        var error = Status switch
        {
            OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered => "Order is already paid.",
            OrderStatus.Cancelled => "Cancelled order cannot be paid.",
            _ when _items.Count == 0 => "Empty order cannot be paid.",
            _ => null
        };

        if (error is not null)
        {
            throw new InvalidOperationException(error);
        }
    }

    public void Pay(PaymentReceipt payment)
    {
        ArgumentNullException.ThrowIfNull(payment);
        EnsureCanBePaid();

        if (payment.Amount != TotalAmount)
        {
            throw new DomainRuleViolationException(
                DomainRules.PaymentMatchesOrderTotal,
                "Payment amount does not match the order total.");
        }

        Payment = payment;
        Status = OrderStatus.Paid;
    }

    public void Ship()
    {
        if (Status != OrderStatus.Paid)
        {
            throw new InvalidOperationException($"Order with status {Status} cannot be shipped.");
        }

        if (Customer.Address is null)
        {
            throw new DomainRuleViolationException(
                DomainRules.ShippingRequiresAddress,
                "Order cannot be shipped without a delivery address.");
        }

        Status = OrderStatus.Shipped;
    }

    public void Deliver()
    {
        if (Status != OrderStatus.Shipped)
        {
            throw new InvalidOperationException($"Order with status {Status} cannot be delivered.");
        }

        Status = OrderStatus.Delivered;
    }

    public void Cancel()
    {
        Status = Status switch
        {
            OrderStatus.Created => OrderStatus.Cancelled,
            OrderStatus.Cancelled => throw new InvalidOperationException("Order is already cancelled."),
            _ => throw new InvalidOperationException($"{Status} order cannot be cancelled.")
        };
    }

    public string GetStatusDescription() => Status switch
    {
        OrderStatus.Created => "Order is created and awaiting payment",
        OrderStatus.Paid => "Order is paid and being prepared for shipment",
        OrderStatus.Shipped => "Order is shipped and on its way to the customer",
        OrderStatus.Delivered => "Order is delivered to the customer",
        OrderStatus.Cancelled => "Order is cancelled",
        _ => "Unknown status"
    };

    public OrderCategory GetOrderCategory() => TotalAmount switch
    {
        < 500m => OrderCategory.Small,
        < 5000m => OrderCategory.Medium,
        _ => OrderCategory.Large
    };

    private OrderItem GetItem(Guid productId) =>
        _items.FirstOrDefault(item => item.Product.Id == productId)
            ?? throw new ArgumentException("Product is not in the order.", nameof(productId));

    private void EnsureCanBeModified()
    {
        if (Status != OrderStatus.Created)
        {
            throw new InvalidOperationException($"Order with status {Status} cannot be modified.");
        }
    }
}
