using OnlineStore.Domain.Entities;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Application.Orders;

public sealed class OrderPaidEventArgs(Order order, PaymentReceipt receipt) : EventArgs
{
    public Order Order { get; } = order;
    public PaymentReceipt Receipt { get; } = receipt;
}
