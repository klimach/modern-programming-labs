namespace OnlineStore.Infrastructure.Persistence;

// Storage model for Order: plain properties for EF Core, so the domain entity keeps its encapsulation.
public sealed class OrderRow
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string Status { get; set; } = "";
    public string? PaymentTransactionId { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? PaidAmount { get; set; }
    public List<OrderLineRow> Lines { get; set; } = [];
}
