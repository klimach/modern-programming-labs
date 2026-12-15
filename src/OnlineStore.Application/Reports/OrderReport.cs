using OnlineStore.Domain.Entities;

namespace OnlineStore.Application.Reports;

public sealed record OrderReport(Guid OrderId, string CustomerName, decimal Total, string Status, int ItemsCount)
{
    public static OrderReport From(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return new OrderReport(
            order.Id,
            order.Customer.Name,
            order.TotalAmount,
            order.Status.ToString(),
            order.Items.Count);
    }
}
