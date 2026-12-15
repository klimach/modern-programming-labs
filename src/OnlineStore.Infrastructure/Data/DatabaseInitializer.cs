using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Infrastructure.Persistence;
using OnlineStore.Infrastructure.Repositories;

namespace OnlineStore.Infrastructure.Data;

public static class DatabaseInitializer
{
    // Fills the in-memory catalog, applies migrations and stores the sample orders on the first start.
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var sampleOrders = new InMemoryRepository<Order>();
        SampleData.Seed(
            services.GetRequiredService<IRepository<Customer>>(),
            services.GetRequiredService<IRepository<Product>>(),
            sampleOrders);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OnlineStoreDbContext>();

        await db.Database.MigrateAsync(cancellationToken);

        if (await db.Orders.AnyAsync(cancellationToken))
        {
            return;
        }

        var orders = scope.ServiceProvider.GetRequiredService<IOrderRepository>();

        foreach (var order in sampleOrders.GetAll())
        {
            await orders.AddAsync(order, cancellationToken);
        }
    }
}
