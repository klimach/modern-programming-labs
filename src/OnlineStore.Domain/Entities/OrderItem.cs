namespace OnlineStore.Domain.Entities;

public sealed class OrderItem
{
    public Product Product { get; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; }
    public decimal Total => UnitPrice * Quantity;

    internal OrderItem(Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(product);
        EnsureQuantityIsPositive(quantity);

        Product = product;
        Quantity = quantity;
        UnitPrice = product.Price;
    }

    internal void IncreaseQuantity(int quantity)
    {
        EnsureQuantityIsPositive(quantity);

        Quantity += quantity;
    }

    internal void ChangeQuantity(int quantity)
    {
        EnsureQuantityIsPositive(quantity);

        Quantity = quantity;
    }

    internal static void EnsureQuantityIsPositive(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }
    }
}
