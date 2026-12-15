namespace OnlineStore.Infrastructure.Persistence;

public sealed class OrderLineRow
{
    public int Id { get; set; }
    public Guid OrderRowId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
