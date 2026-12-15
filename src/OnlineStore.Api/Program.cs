using OnlineStore.Api.Endpoints;
using OnlineStore.Api.ErrorHandling;
using OnlineStore.Infrastructure;
using OnlineStore.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOnlineStoreDatabase(
    builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured."));
builder.Services.AddOnlineStore(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapCatalogEndpoints();
app.MapOrderEndpoints();

await DatabaseInitializer.InitializeAsync(app.Services);

app.Run();
