using OnlineStore.Api.Contracts;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Api.Endpoints;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/customers", (IRepository<Customer> customers) =>
                TypedResults.Ok(customers.GetAll()
                    .Select(customer => new CustomerResponse(customer.Id, customer.Name, customer.Email, customer.Address is not null))
                    .ToList()))
            .WithTags("Catalog");

        app.MapGet("/products", (IRepository<Product> products) =>
                TypedResults.Ok(products.GetAll()
                    .Select(product => new ProductResponse(product.Id, product.Name, product.Price))
                    .ToList()))
            .WithTags("Catalog");

        return app;
    }
}
