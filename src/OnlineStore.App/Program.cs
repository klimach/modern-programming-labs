using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OnlineStore.App;
using OnlineStore.App.Demos;
using OnlineStore.App.Utils;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Orders.Discounts;
using OnlineStore.Application.Payments;
using OnlineStore.Application.Repositories;
using OnlineStore.Application.Statistics;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.ValueObjects;
using OnlineStore.Infrastructure;
using OnlineStore.Infrastructure.Data;
using OnlineStore.Infrastructure.Events;
using OnlineStore.Infrastructure.Payments;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "HH:mm:ss ";
});
// The console demo prints OrderService messages directly, so they stay in order with the rest of the output.
builder.Services.AddSingleton(_ => new OrderService(message => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}")));
builder.Services.AddOnlineStore(builder.Configuration);

using var host = builder.Build();
var services = host.Services;
var configuration = builder.Configuration;

const string CardNumber = "4111111111111111";
const string Iban = "UA213223130000026007233566001";

var output = new StringBuilder()
    .AppendLine("Modern Programming Course")
    .AppendLine()
    .AppendLine($"Student: {StudentInfo.FullName}")
    .AppendLine($"Group: {StudentInfo.Group}")
    .AppendLine()
    .AppendLine($"Variant: {StudentInfo.Variant}")
    .AppendLine($"Domain: {StudentInfo.Domain}")
    .AppendLine()
    .AppendLine($".NET: {FrameworkUtils.GetDotNetVersion()}");

Console.Write(output);

Action<string> logger = message => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");

var orderService = services.GetRequiredService<OrderService>();
var notificationService = new NotificationService(message => Console.WriteLine($"  Notification: {message}"));
var loggingService = new LoggingService(logger);

orderService.OrderPaid += notificationService.Handle;
orderService.OrderPaid += loggingService.Handle;

var customer = new Customer
{
    Name = "Oleksandr Klimach",
    Email = "oleksandr@example.com",
    Address = new Address("Poltava", "Shevchenka", "12", "36000"),
    PhoneNumber = "+380501234567"
};

var guest = new Customer { Name = "Guest Customer", Email = "guest@example.com" };

PrintCustomer(customer);
PrintCustomer(guest);

var laptop = new Product("Laptop", 45000m);
var mouse = new Product("Mouse", 800m);
var headphones = new Product("Headphones", 3500m);

Console.WriteLine();

var cardOrder = new Order(customer);
orderService.AddItem(cardOrder, laptop, 1);
orderService.AddItem(cardOrder, mouse, 1);
orderService.AddItem(cardOrder, mouse, 1);

var transferOrder = new Order(customer);
transferOrder.AddItem(headphones, 1);
transferOrder.ChangeItemQuantity(headphones.Id, 2);
transferOrder.AddItem(mouse, 1);
transferOrder.RemoveItem(mouse.Id);

IPaymentMethod paymentMethod = new CardPayment(CardNumber);
orderService.Pay(cardOrder, paymentMethod);
PrintOrder(cardOrder);

paymentMethod = new BankTransferPayment(Iban);
orderService.Pay(transferOrder, paymentMethod);
orderService.Ship(transferOrder);
transferOrder.Deliver();
PrintOrder(transferOrder);

var smallOrder = new Order(guest);
smallOrder.AddItem(mouse, 1);
orderService.Pay(smallOrder, new CardPayment(CardNumber));
PrintOrder(smallOrder);

laptop.ChangePrice(42000m);
var paidLaptop = cardOrder.Items.First(item => item.Product == laptop);

Console.WriteLine();
Console.WriteLine($"Laptop price changed to {laptop.Price:0.00} UAH, paid order keeps {paidLaptop.UnitPrice:0.00} UAH");

var cancelledOrder = new Order(customer);
cancelledOrder.AddItem(mouse, 1);
orderService.Cancel(cancelledOrder);

ValidationDemo.Run(orderService, customer, guest);

var customerRepository = services.GetRequiredService<IRepository<Customer>>();
var productRepository = services.GetRequiredService<IRepository<Product>>();
var orderRepository = services.GetRequiredService<IRepository<Order>>();

SampleData.Seed(customerRepository, productRepository, orderRepository);

var statistics = services.GetRequiredService<OrderStatisticsService>();

Console.WriteLine();
Console.WriteLine(
    $"Sample data: {customerRepository.GetAll().Count} customers, " +
    $"{productRepository.GetAll().Count} products, {orderRepository.GetAll().Count} orders");

var largeOrders = statistics.GetOrdersWithTotalAbove(1000m);
Console.WriteLine();
Console.WriteLine($"Orders with total > 1000 UAH: {largeOrders.Count}");

Console.WriteLine();
Console.WriteLine("Top 5 most expensive orders:");
foreach (var order in statistics.GetMostExpensiveOrders(5))
{
    Console.WriteLine($"  {order.TotalAmount,10:0.00} UAH  {order.Customer.Name} ({order.Status})");
}

Console.WriteLine();
Console.WriteLine($"Total sales: {statistics.GetTotalSales():0.00} UAH");
Console.WriteLine($"Average order value: {statistics.GetAverageOrderValue():0.00} UAH");

Console.WriteLine();
Console.WriteLine("Orders per customer:");
foreach (var (buyer, orderCount) in statistics.GetOrderCountByCustomer())
{
    Console.WriteLine($"  {buyer.Name}: {orderCount}");
}

Console.WriteLine();
Console.WriteLine($"Ordered products: {string.Join(", ", statistics.GetOrderedProducts().Select(product => product.Name))}");

Console.WriteLine();
Console.WriteLine("Top 3 products by sold quantity:");
foreach (var (product, quantitySold) in statistics.GetBestSellingProducts(3))
{
    Console.WriteLine($"  {product.Name}: {quantitySold}");
}

Console.WriteLine();
Console.WriteLine("Customers who spent more than 5000 UAH:");
foreach (var (buyer, totalSpent) in statistics.GetCustomersWithSpendingAbove(5000m))
{
    Console.WriteLine($"  {buyer.Name}: {totalSpent:0.00} UAH");
}

Console.WriteLine();
Console.WriteLine($"Any order > 10000 UAH: {(statistics.HasOrderWithTotalAbove(10000m) ? "yes" : "no")}");

Console.WriteLine();
Console.WriteLine("Spending by customer id:");
foreach (var (customerId, totalSpent) in statistics.GetSpendingByCustomerId())
{
    Console.WriteLine($"  {customerId} ({customerRepository.GetById(customerId)?.Name}): {totalSpent:0.00} UAH");
}

var sampleOrders = orderRepository.GetAll().ToList();

Console.WriteLine();
Console.WriteLine($"Large orders (total >= {OrderPredicates.LargeOrderThreshold:0} UAH): {sampleOrders.FindAll(OrderPredicates.IsLarge).Count}");

Console.WriteLine();
Console.WriteLine("Discount policies for the most expensive order:");
var mostExpensiveOrder = statistics.GetMostExpensiveOrders(1)[0];
Console.WriteLine($"  {mostExpensiveOrder.GetSummary()}");
Console.WriteLine($"  Large order: {(mostExpensiveOrder.IsLargeOrder() ? "yes" : "no")}");

(string Name, Func<decimal, decimal> Policy)[] discountPolicies =
[
    ("No discount", DiscountPolicies.NoDiscount),
    ("10% discount", DiscountPolicies.TenPercentDiscount),
    ("20% discount", DiscountPolicies.TwentyPercentDiscount)
];

foreach (var (name, policy) in discountPolicies)
{
    Console.WriteLine($"  {name}: {mostExpensiveOrder.GetTotalWithDiscount(policy):0.00} UAH");
}

await ReportDemo.RunAsync(configuration, orderRepository.GetAll());
await ContactsDemo.RunAsync(configuration);

await ApplicationServiceDemo.RunAsync(services);

static void PrintCustomer(Customer customer)
{
    Console.WriteLine();
    Console.WriteLine($"Customer: {customer.Name} <{customer.Email}>");
    Console.WriteLine($"  Phone: {customer.PhoneNumber ?? "not specified"}");
    Console.WriteLine($"  Address: {customer.Address?.ToString() ?? "not specified"}");
}

static void PrintOrder(Order order)
{
    Console.WriteLine();
    Console.WriteLine($"Order for {order.Customer.Name}: {order.Status} - {order.GetStatusDescription()}");

    foreach (var item in order.Items)
    {
        Console.WriteLine($"  {item.Product.Name} x{item.Quantity} = {item.Total:0.00} UAH");
    }

    Console.WriteLine($"  Total: {order.TotalAmount:0.00} UAH ({order.GetOrderCategory()})");
    Console.WriteLine($"  Free delivery: {(order.HasFreeDelivery ? "yes" : "no")}");
    Console.WriteLine($"  Paid with: {order.Payment?.PaymentMethod}");
    Console.WriteLine($"  Transaction: {order.Payment?.TransactionId}");
}
