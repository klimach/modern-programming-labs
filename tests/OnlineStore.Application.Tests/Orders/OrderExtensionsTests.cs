using OnlineStore.Application.Orders;
using OnlineStore.Application.Orders.Discounts;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Application.Tests.Orders;

public class OrderExtensionsTests
{
    private readonly Customer _customer = new() { Name = "Oleksandr Klimach", Email = "oleksandr@example.com" };

    [Theory]
    [InlineData(4999, false)]
    [InlineData(5000, true)]
    [InlineData(12000, true)]
    public void IsLargeOrder_UsesFiveThousandThreshold(decimal price, bool expected)
    {
        var order = CreateOrder(price);

        Assert.Equal(expected, order.IsLargeOrder());
        Assert.Equal(expected, OrderPredicates.IsLarge(order));
    }

    [Fact]
    public void GetSummary_ContainsCustomerStatusTotalAndItems()
    {
        var order = CreateOrder(1500m);

        Assert.Equal("Oleksandr Klimach | Created | 1500.00 UAH | Item x1", order.GetSummary());
    }

    [Fact]
    public void GetTotalWithDiscount_AppliesPolicy()
    {
        var order = CreateOrder(1000m);

        Assert.Equal(1000m, order.GetTotalWithDiscount(DiscountPolicies.NoDiscount));
        Assert.Equal(900m, order.GetTotalWithDiscount(DiscountPolicies.TenPercentDiscount));
        Assert.Equal(800m, order.GetTotalWithDiscount(DiscountPolicies.TwentyPercentDiscount));
    }

    private Order CreateOrder(decimal price)
    {
        var order = new Order(_customer);
        order.AddItem(new Product("Item", price), 1);

        return order;
    }
}
