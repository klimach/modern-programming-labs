using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.ValueObjects;
using OnlineStore.Infrastructure.Persistence;
using OnlineStore.Infrastructure.Repositories;

namespace OnlineStore.Infrastructure.Tests.Persistence;

public sealed class EfOrderRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly InMemoryRepository<Customer> _customers = new();
    private readonly Customer _customer = new(Guid.NewGuid())
    {
        Name = "Sofiia Moroz",
        Email = "sofiia@example.com",
        Address = new Address("Odesa", "Derybasivska", "8", "65000")
    };
    private readonly Product _mouse = new("Mouse", 800m);
    private readonly Product _cable = new("USB-C Cable", 350m);

    public EfOrderRepositoryTests()
    {
        _connection.Open();
        _customers.Add(_customer);

        using var db = CreateContext();
        db.Database.Migrate();
    }

    [Fact]
    public async Task AddAsync_StoresOrderWithLinesForANewContext()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 2);
        order.AddItem(_cable, 1);

        await CreateRepository().AddAsync(order);
        var loaded = await CreateRepository().GetByIdAsync(order.Id);

        Assert.NotNull(loaded);
        Assert.Equal(_customer, loaded.Customer);
        Assert.Equal(OrderStatus.Created, loaded.Status);
        Assert.Equal(1950m, loaded.TotalAmount);
        Assert.Equal(["Mouse", "USB-C Cable"], loaded.Items.Select(item => item.Product.Name));
    }

    [Fact]
    public async Task UpdateAsync_StoresStatusAndPayment()
    {
        var order = new Order(_customer);
        order.AddItem(_mouse, 1);
        await CreateRepository().AddAsync(order);

        order.Pay(new PaymentReceipt("CARD-1", "Card **** 1111", 800m));
        await CreateRepository().UpdateAsync(order);
        var loaded = await CreateRepository().GetByIdAsync(order.Id);

        Assert.Equal(OrderStatus.Paid, loaded!.Status);
        Assert.Equal(order.Payment, loaded.Payment);
    }

    [Fact]
    public async Task GetAllAsync_FiltersByStatus()
    {
        var created = new Order(_customer);
        created.AddItem(_mouse, 1);
        var cancelled = new Order(_customer);
        cancelled.AddItem(_cable, 1);
        cancelled.Cancel();

        var repository = CreateRepository();
        await repository.AddAsync(created);
        await repository.AddAsync(cancelled);

        var all = await CreateRepository().GetAllAsync();
        var onlyCancelled = await CreateRepository().GetAllAsync(OrderStatus.Cancelled);

        Assert.Equal(2, all.Count);
        Assert.Equal(cancelled.Id, Assert.Single(onlyCancelled).Id);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull()
    {
        Assert.Null(await CreateRepository().GetByIdAsync(Guid.NewGuid()));
    }

    private OnlineStoreDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<OnlineStoreDbContext>().UseSqlite(_connection).Options);

    private EfOrderRepository CreateRepository() => new(CreateContext(), _customers);

    public void Dispose() => _connection.Dispose();
}
