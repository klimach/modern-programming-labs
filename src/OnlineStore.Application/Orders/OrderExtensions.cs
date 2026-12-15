using OnlineStore.Domain.Entities;

namespace OnlineStore.Application.Orders;

public static class OrderExtensions
{
    public static bool IsLargeOrder(this Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return OrderPredicates.IsLarge(order);
    }

    public static string GetSummary(this Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var items = string.Join(", ", order.Items.Select(item => $"{item.Product.Name} x{item.Quantity}"));

        return $"{order.Customer.Name} | {order.Status} | {order.TotalAmount:0.00} UAH | {items}";
    }

    extension(Order order)
    {
        public decimal GetTotalWithDiscount(Func<decimal, decimal> discountPolicy)
        {
            ArgumentNullException.ThrowIfNull(discountPolicy);

            return Math.Round(discountPolicy(order.TotalAmount), 2);
        }
    }
}
