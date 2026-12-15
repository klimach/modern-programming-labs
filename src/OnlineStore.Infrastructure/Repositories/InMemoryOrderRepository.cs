using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;

namespace OnlineStore.Infrastructure.Repositories;

// Orders live in the shared IRepository<Order>, so they are lost when the process stops.
public sealed class InMemoryOrderRepository(IRepository<Order> orders) : IOrderRepository
{
    public Task<IReadOnlyList<Order>> GetAllAsync(OrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Order> result = orders.GetAll()
            .Where(order => status is null || order.Status == status)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(orders.GetById(id));

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        orders.Add(order);

        return Task.CompletedTask;
    }

    // The order object itself is stored, so its changes are already visible.
    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
