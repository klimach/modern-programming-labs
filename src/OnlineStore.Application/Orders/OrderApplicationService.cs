using Microsoft.Extensions.Logging;
using OnlineStore.Application.Notifications;
using OnlineStore.Application.Payments;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Application.Orders;

// Coordinates the payment use case: loads the order, delegates the rules to Order via OrderService,
// then notifies the customer. Business rules stay in the domain model.
public sealed class OrderApplicationService(
    IRepository<Order> orders,
    OrderService orderService,
    INotificationService notifications,
    ILogger<OrderApplicationService> logger)
{
    public PaymentReceipt PayOrder(Guid orderId, IPaymentMethod paymentMethod)
    {
        ArgumentNullException.ThrowIfNull(paymentMethod);

        var order = orders.GetById(orderId)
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

        notifications.Notify(order.Customer.Email, $"Your order {order.Id} for {receipt.Amount:0.00} UAH is paid.");
        logger.LogInformation("Order {OrderId} paid, transaction {TransactionId}", order.Id, receipt.TransactionId);

        return receipt;
    }
}
