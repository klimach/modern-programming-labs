using OnlineStore.Application.Orders;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.ValueObjects;
using OnlineStore.Infrastructure.Payments;

namespace OnlineStore.Infrastructure.Data;

public static class SampleData
{
    private const string CardNumber = "4111111111111111";

    private static readonly OrderService OrderService = new();

    public static void Seed(IRepository<Customer> customers, IRepository<Product> products, IRepository<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(customers);
        ArgumentNullException.ThrowIfNull(products);
        ArgumentNullException.ThrowIfNull(orders);

        var oleksandr = CreateCustomer(1, "Oleksandr Klimach", "oleksandr@example.com", new Address("Poltava", "Shevchenka", "12", "36000"));
        var iryna = CreateCustomer(2, "Iryna Bondar", "iryna@example.com", new Address("Kyiv", "Khreshchatyk", "22", "01001"));
        var maksym = CreateCustomer(3, "Maksym Tkachenko", "maksym@example.com", new Address("Lviv", "Svobody", "5", "79000"));
        var olena = CreateCustomer(4, "Olena Shevchuk", "olena@example.com", new Address("Kharkiv", "Sumska", "40", "61000"));
        var dmytro = CreateCustomer(5, "Dmytro Kovalenko", "dmytro@example.com", address: null);
        var sofiia = CreateCustomer(6, "Sofiia Moroz", "sofiia@example.com", new Address("Odesa", "Derybasivska", "8", "65000"));

        foreach (var customer in new[] { oleksandr, iryna, maksym, olena, dmytro, sofiia })
        {
            customers.Add(customer);
        }

        var laptop = new Product(ProductId(1), "Laptop", 42000m);
        var smartphone = new Product(ProductId(2), "Smartphone", 28000m);
        var tablet = new Product(ProductId(3), "Tablet", 16000m);
        var monitor = new Product(ProductId(4), "Monitor", 9500m);
        var headphones = new Product(ProductId(5), "Headphones", 3500m);
        var keyboard = new Product(ProductId(6), "Keyboard", 2200m);
        var webcam = new Product(ProductId(7), "Webcam", 1900m);
        var powerBank = new Product(ProductId(8), "Power Bank", 1200m);
        var mouse = new Product(ProductId(9), "Mouse", 800m);
        var cable = new Product(ProductId(10), "USB-C Cable", 350m);

        foreach (var product in new[] { laptop, smartphone, tablet, monitor, headphones, keyboard, webcam, powerBank, mouse, cable })
        {
            products.Add(product);
        }

        Order[] sampleOrders =
        [
            CreateOrder(oleksandr, OrderStatus.Delivered, (laptop, 1), (mouse, 1)),
            CreateOrder(oleksandr, OrderStatus.Delivered, (cable, 2)),
            CreateOrder(oleksandr, OrderStatus.Paid, (headphones, 1)),
            CreateOrder(oleksandr, OrderStatus.Created, (monitor, 1)),
            CreateOrder(iryna, OrderStatus.Delivered, (smartphone, 1), (powerBank, 1)),
            CreateOrder(iryna, OrderStatus.Shipped, (cable, 3)),
            CreateOrder(iryna, OrderStatus.Cancelled, (tablet, 1)),
            CreateOrder(iryna, OrderStatus.Delivered, (keyboard, 1), (mouse, 1)),
            CreateOrder(maksym, OrderStatus.Delivered, (monitor, 2), (keyboard, 1)),
            CreateOrder(maksym, OrderStatus.Delivered, (mouse, 2)),
            CreateOrder(maksym, OrderStatus.Created, (webcam, 1)),
            CreateOrder(olena, OrderStatus.Delivered, (tablet, 1)),
            CreateOrder(olena, OrderStatus.Paid, (mouse, 1), (cable, 1)),
            CreateOrder(olena, OrderStatus.Shipped, (powerBank, 2)),
            CreateOrder(dmytro, OrderStatus.Paid, (keyboard, 1)),
            CreateOrder(dmytro, OrderStatus.Paid, (cable, 1)),
            CreateOrder(dmytro, OrderStatus.Cancelled, (laptop, 1)),
            CreateOrder(sofiia, OrderStatus.Delivered, (webcam, 1), (headphones, 1)),
            CreateOrder(sofiia, OrderStatus.Shipped, (mouse, 3)),
            CreateOrder(sofiia, OrderStatus.Paid, (cable, 4))
        ];

        foreach (var order in sampleOrders)
        {
            orders.Add(order);
        }
    }

    private static Customer CreateCustomer(int number, string name, string email, Address? address) =>
        new(CustomerId(number)) { Name = name, Email = email, Address = address };

    // Fixed ids keep the catalog stable between restarts, so stored orders still point to existing customers and products.
    private static Guid CustomerId(int number) => Guid.Parse($"00000000-0000-0000-0001-{number:D12}");

    private static Guid ProductId(int number) => Guid.Parse($"00000000-0000-0000-0002-{number:D12}");

    private static Order CreateOrder(Customer customer, OrderStatus status, params (Product Product, int Quantity)[] items)
    {
        var order = new Order(customer);

        foreach (var (product, quantity) in items)
        {
            order.AddItem(product, quantity);
        }

        if (status == OrderStatus.Cancelled)
        {
            order.Cancel();
            return order;
        }

        if (status >= OrderStatus.Paid)
        {
            OrderService.Pay(order, new CardPayment(CardNumber));
        }

        if (status >= OrderStatus.Shipped)
        {
            order.Ship();
        }

        if (status >= OrderStatus.Delivered)
        {
            order.Deliver();
        }

        return order;
    }
}
