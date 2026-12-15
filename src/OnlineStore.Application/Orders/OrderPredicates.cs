using OnlineStore.Domain.Entities;

namespace OnlineStore.Application.Orders;

public static class OrderPredicates
{
    public const decimal LargeOrderThreshold = 5000m;

    public static readonly Predicate<Order> IsLarge = order => order.TotalAmount >= LargeOrderThreshold;
}
