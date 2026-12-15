using OnlineStore.Api.Endpoints;
using OnlineStore.Api.ErrorHandling;
using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Entities;
using OnlineStore.Infrastructure;
using OnlineStore.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOnlineStore(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapCatalogEndpoints();
app.MapOrderEndpoints();

SampleData.Seed(
    app.Services.GetRequiredService<IRepository<Customer>>(),
    app.Services.GetRequiredService<IRepository<Product>>(),
    app.Services.GetRequiredService<IRepository<Order>>());

app.Run();
