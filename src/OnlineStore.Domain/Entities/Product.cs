using OnlineStore.Domain.Common;

namespace OnlineStore.Domain.Entities;

public sealed class Product : Entity
{
    public string Name { get; }
    public decimal Price { get; private set; }

    public Product(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name cannot be empty.", nameof(name));
        }

        EnsurePriceIsPositive(price);

        Name = name;
        Price = price;
    }

    public void ChangePrice(decimal newPrice)
    {
        EnsurePriceIsPositive(newPrice);

        Price = newPrice;
    }

    private static void EnsurePriceIsPositive(decimal price)
    {
        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Product price must be greater than zero.");
        }
    }
}
