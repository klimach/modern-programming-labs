using OnlineStore.Application.Orders;
using OnlineStore.Domain.Entities;
using OnlineStore.Domain.Exceptions;
using OnlineStore.Domain.ValueObjects;
using OnlineStore.Infrastructure.Payments;

namespace OnlineStore.App.Demos;

public static class ValidationDemo
{
    private const string CardNumber = "4111111111111111";

    public static void Run(OrderService orderService, Customer customer, Customer guest)
    {
        var laptop = new Product("Laptop", 45000m);
        var mouse = new Product("Mouse", 800m);

        var order = new Order(customer);
        order.AddItem(laptop, 1);
        order.AddItem(mouse, 1);

        var paidEvents = 0;
        EventHandler<OrderPaidEventArgs> countPaidEvents = (_, e) => paidEvents += e.Order == order ? 1 : 0;
        orderService.OrderPaid += countPaidEvents;

        Console.WriteLine();
        Console.WriteLine("Validation demo:");

        Run(order, "AddItem(quantity = -2)", () => order.AddItem(mouse, -2));
        Run(order, "Pay(amount = 1.00)", () => order.Pay(new PaymentReceipt("TEST-1", "Test", 1m)));
        Run(order, "Pay()", () => orderService.Pay(order, new CardPayment(CardNumber)));
        Run(order, "Pay() again", () => orderService.Pay(order, new CardPayment(CardNumber)));
        Run(order, "AddItem() to a paid order", () => order.AddItem(mouse, 1));
        Run(order, "Cancel() a paid order", order.Cancel);

        var guestOrder = new Order(guest);
        guestOrder.AddItem(mouse, 1);
        orderService.Pay(guestOrder, new CardPayment(CardNumber));
        Run(guestOrder, "Ship() without delivery address", guestOrder.Ship);

        Run(null, "new Product(name = \"\")", () => new Product("", 100m));
        Run(null, "new Product(price = 0)", () => new Product("Gift card", 0m));
        Run(null, "new Address(postalCode = \"3600\")", () => new Address("Poltava", "Shevchenka", "12", "3600"));
        Run(null, "new CardPayment(invalid number)", () => new CardPayment("4111111111111112"));

        orderService.OrderPaid -= countPaidEvents;

        Console.WriteLine();
        Console.WriteLine($"OrderPaid raised for the demo order: {paidEvents} time(s)");

        AddItemFromInput(mouse, customer);
    }

    private static void AddItemFromInput(Product product, Customer customer)
    {
        Console.WriteLine();
        Console.Write($"Enter quantity of {product.Name} to order: ");

        var input = Console.ReadLine();

        if (!int.TryParse(input, out var quantity))
        {
            Console.WriteLine($"Error: '{input}' is not a valid integer.");
            return;
        }

        var order = new Order(customer);
        Run(order, $"AddItem(quantity = {quantity})", () => order.AddItem(product, quantity));
    }

    private static void Run(Order? order, string operation, Action action)
    {
        Console.WriteLine();
        Console.WriteLine($"Operation: {operation}");

        try
        {
            action();
            Console.WriteLine("Result: OK");
        }
        catch (DomainRuleViolationException exception)
        {
            Console.WriteLine($"Rule violated ({exception.Rule}): {exception.Message}");
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Invalid operation: {exception.Message}");
        }
        catch (ArgumentException exception)
        {
            Console.WriteLine($"Invalid argument: {GetMessage(exception)}");
        }

        if (order is not null)
        {
            Console.WriteLine($"Order status: {order.Status}");
            Console.WriteLine($"Order items count: {order.Items.Count}");
        }
    }

    // ArgumentException appends " (Parameter 'name')" to the message; the console shows only the text.
    private static string GetMessage(ArgumentException exception) =>
        exception.ParamName is null
            ? exception.Message
            : exception.Message.Replace($" (Parameter '{exception.ParamName}')", string.Empty);
}
