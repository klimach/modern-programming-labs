using OnlineStore.Application.Payments;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Application.Orders;

public sealed class OrderService(Action<string>? log = null)
{
    private readonly Action<string> _log = log ?? (_ => { });

    public event EventHandler<OrderPaidEventArgs>? OrderPaid;

    public void AddItem(Order order, Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(order);

        order.AddItem(product, quantity);
        _log($"Added {quantity} x {product.Name} to order {order.Id}");
    }

    public PaymentReceipt Pay(Order order, IPaymentMethod paymentMethod)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(paymentMethod);

        order.EnsureCanBePaid();

        var receipt = paymentMethod.Pay(order.TotalAmount);
        order.Pay(receipt);
        _log($"Order {order.Id} paid: {receipt.Amount:0.00} UAH via {receipt.PaymentMethod}");

        OrderPaid?.Invoke(this, new OrderPaidEventArgs(order, receipt));

        return receipt;
    }

    public void Ship(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        order.Ship();
        _log($"Order {order.Id} shipped to {order.Customer.Address}");
    }

    public void Cancel(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        order.Cancel();
        _log($"Order {order.Id} cancelled");
    }
}
