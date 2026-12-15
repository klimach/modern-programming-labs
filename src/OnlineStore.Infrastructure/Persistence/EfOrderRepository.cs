using Microsoft.EntityFrameworkCore;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.ValueObjects;

namespace OnlineStore.Infrastructure.Persistence;

// Maps Order to OrderRow/OrderLineRow and back. Customers come from the catalog by CustomerId;
// order lines keep the product name and the price at the moment of ordering.
public sealed class EfOrderRepository(OnlineStoreDbContext db, IRepository<Customer> customers) : IOrderRepository
{
    public async Task<IReadOnlyList<Order>> GetAllAsync(OrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = db.Orders.AsNoTracking().Include(order => order.Lines).AsQueryable();

        if (status is not null)
        {
            var statusName = status.Value.ToString();
            query = query.Where(order => order.Status == statusName);
        }

        var rows = await query.ToListAsync(cancellationToken);

        return rows.Select(ToDomain).ToList();
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await db.Orders
            .AsNoTracking()
            .Include(order => order.Lines)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

        return row is null ? null : ToDomain(row);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var row = new OrderRow { Id = order.Id, CustomerId = order.Customer.Id };
        CopyState(order, row);

        db.Orders.Add(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var row = await db.Orders
            .Include(existing => existing.Lines)
            .FirstOrDefaultAsync(existing => existing.Id == order.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Order {order.Id} was not found.");

        CopyState(order, row);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void CopyState(Order order, OrderRow row)
    {
        row.CustomerName = order.Customer.Name;
        row.Status = order.Status.ToString();
        row.PaymentTransactionId = order.Payment?.TransactionId;
        row.PaymentMethod = order.Payment?.PaymentMethod;
        row.PaidAmount = order.Payment?.Amount;

        row.Lines.Clear();
        row.Lines.AddRange(order.Items.Select(item => new OrderLineRow
        {
            ProductId = item.Product.Id,
            ProductName = item.Product.Name,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice
        }));
    }

    private Order ToDomain(OrderRow row)
    {
        var customer = customers.GetById(row.CustomerId)
            ?? throw new InvalidOperationException($"Customer {row.CustomerId} of order {row.Id} is not in the catalog.");

        var payment = row.PaymentTransactionId is null
            ? null
            : new PaymentReceipt(row.PaymentTransactionId, row.PaymentMethod!, row.PaidAmount!.Value);

        var items = row.Lines
            .OrderBy(line => line.Id)
            .Select(line => (new Product(line.ProductId, line.ProductName, line.UnitPrice), line.Quantity, line.UnitPrice));

        return Order.Restore(row.Id, customer, Enum.Parse<OrderStatus>(row.Status), items, payment);
    }
}
