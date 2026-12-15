using Microsoft.AspNetCore.Http.HttpResults;
using OnlineStore.Api.Contracts;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Payments;
using OnlineStore.Domain.Enums;
using OnlineStore.Infrastructure.Payments;

namespace OnlineStore.Api.Endpoints;

// Handlers only translate HTTP to application calls; rule violations surface as exceptions
// and are mapped to status codes by DomainExceptionHandler.
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapGet("/", GetOrdersAsync);
        orders.MapGet("/{id:guid}", GetOrderAsync).WithName("GetOrder");
        orders.MapPost("/", CreateOrderAsync);
        orders.MapPost("/{id:guid}/pay", PayOrderAsync);

        return app;
    }

    private static async Task<Results<Ok<List<OrderResponse>>, ValidationProblem>> GetOrdersAsync(
        string? status,
        OrderApplicationService service,
        CancellationToken cancellationToken)
    {
        OrderStatus? statusFilter = null;

        if (status is not null)
        {
            if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["status"] = [$"Unknown status '{status}'. Allowed: {string.Join(", ", Enum.GetNames<OrderStatus>())}."]
                });
            }

            statusFilter = parsed;
        }

        var result = await service.GetOrdersAsync(statusFilter, cancellationToken);

        return TypedResults.Ok(result.Select(OrderResponse.From).ToList());
    }

    private static async Task<Results<Ok<OrderResponse>, NotFound>> GetOrderAsync(
        Guid id,
        OrderApplicationService service,
        CancellationToken cancellationToken)
    {
        var order = await service.GetOrderAsync(id, cancellationToken);

        return order is null ? TypedResults.NotFound() : TypedResults.Ok(OrderResponse.From(order));
    }

    private static async Task<CreatedAtRoute<OrderResponse>> CreateOrderAsync(
        CreateOrderRequest request,
        OrderApplicationService service,
        CancellationToken cancellationToken)
    {
        var lines = (request.Items ?? [])
            .Select(item => new OrderLine(item.ProductId, item.Quantity))
            .ToList();

        var order = await service.CreateOrderAsync(request.CustomerId, lines, cancellationToken);

        return TypedResults.CreatedAtRoute(OrderResponse.From(order), "GetOrder", new { id = order.Id });
    }

    private static async Task<Ok<PaymentResponse>> PayOrderAsync(
        Guid id,
        PayOrderRequest request,
        OrderApplicationService service,
        CancellationToken cancellationToken)
    {
        var receipt = await service.PayOrderAsync(id, CreatePaymentMethod(request), cancellationToken);

        return TypedResults.Ok(new PaymentResponse(receipt.TransactionId, receipt.PaymentMethod, receipt.Amount));
    }

    private static IPaymentMethod CreatePaymentMethod(PayOrderRequest request) => request switch
    {
        { CardNumber: { } cardNumber, Iban: null } => new CardPayment(cardNumber),
        { CardNumber: null, Iban: { } iban } => new BankTransferPayment(iban),
        _ => throw new ArgumentException("Specify either cardNumber or iban.", nameof(request))
    };
}
