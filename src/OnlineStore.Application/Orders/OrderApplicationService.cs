using Microsoft.Extensions.Logging;
using OnlineStore.Application.Notifications;
using OnlineStore.Application.Payments;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Application.Orders;

// Coordinates order use cases: loads data, delegates the rules to Order via OrderService,
// saves the result and notifies the customer. Business rules stay in the domain model.
public sealed class OrderApplicationService(
    IOrderRepository orders,
    IRepository<Customer> customers,
    IRepository<Product> products,
    OrderService orderService,
    INotificationService notifications,
    ILogger<OrderApplicationService> logger)
{
    public Task<IReadOnlyList<Order>> GetOrdersAsync(OrderStatus? status = null, CancellationToken cancellationToken = default) =>
        orders.GetAllAsync(status, cancellationToken);

    public Task<Order?> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        orders.GetByIdAsync(orderId, cancellationToken);

    public async Task<Order> CreateOrderAsync(
        Guid customerId,
        IReadOnlyCollection<OrderLine> lines,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var customer = customers.GetById(customerId)
            ?? throw new ArgumentException($"Customer {customerId} was not found.", nameof(customerId));

        if (lines.Count == 0)
        {
            throw new ArgumentException("Order must contain at least one item.", nameof(lines));
        }

        var order = new Order(customer);

        foreach (var line in lines)
        {
            var product = products.GetById(line.ProductId)
                ?? throw new ArgumentException($"Product {line.ProductId} was not found.", nameof(lines));

            order.AddItem(product, line.Quantity);
        }

        await orders.AddAsync(order, cancellationToken);
        logger.LogInformation("Order {OrderId} created for customer {CustomerId} with {ItemsCount} items", order.Id, customer.Id, order.Items.Count);

        return order;
    }

    public async Task<PaymentReceipt> PayOrderAsync(
        Guid orderId,
        IPaymentMethod paymentMethod,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paymentMethod);

        var order = await orders.GetByIdAsync(orderId, cancellationToken)
            ?? throw new KeyNotFoundException($"Order {orderId} was not found.");

        logger.LogInformation("Paying order {OrderId} for {Amount} UAH via {PaymentMethod}", order.Id, order.TotalAmount, paymentMethod.Name);

        PaymentReceipt receipt;

        try
        {
            receipt = orderService.Pay(order, paymentMethod);
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning("Payment of order {OrderId} with status {Status} rejected: {Reason}", order.Id, order.Status, exception.Message);
            throw;
        }

        await orders.UpdateAsync(order, cancellationToken);

        notifications.Notify(order.Customer.Email, $"Your order {order.Id} for {receipt.Amount:0.00} UAH is paid.");
        logger.LogInformation("Order {OrderId} paid, transaction {TransactionId}", order.Id, receipt.TransactionId);

        return receipt;
    }
}

public sealed record OrderLine(Guid ProductId, int Quantity);
