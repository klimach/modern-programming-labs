using OnlineStore.Domain.Entities;

namespace OnlineStore.Api.Contracts;

public sealed record CreateOrderRequest(Guid CustomerId, IReadOnlyList<CreateOrderItemRequest>? Items);

public sealed record CreateOrderItemRequest(Guid ProductId, int Quantity);

// Exactly one of the fields must be set.
public sealed record PayOrderRequest(string? CardNumber, string? Iban);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string Status,
    decimal Total,
    IReadOnlyList<OrderItemResponse> Items,
    PaymentResponse? Payment)
{
    public static OrderResponse From(Order order) => new(
        order.Id,
        order.Customer.Id,
        order.Customer.Name,
        order.Status.ToString(),
        order.TotalAmount,
        order.Items
            .Select(item => new OrderItemResponse(item.Product.Id, item.Product.Name, item.Quantity, item.UnitPrice, item.Total))
            .ToList(),
        order.Payment is { } payment
            ? new PaymentResponse(payment.TransactionId, payment.PaymentMethod, payment.Amount)
            : null);
}

public sealed record OrderItemResponse(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal Total);

public sealed record PaymentResponse(string TransactionId, string PaymentMethod, decimal Amount);
