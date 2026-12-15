using System.Text.Json;
using OnlineStore.Application.Reports;
using OnlineStore.Domain.Entities;
using OnlineStore.Infrastructure.Reports;

namespace OnlineStore.Infrastructure.Tests.Reports;

public sealed class JsonOrderReportStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"onlinestore-{Guid.NewGuid():N}");

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_ReturnsSameReports()
    {
        var store = new JsonOrderReportStore(Path.Combine(_directory, "data", "report.json"));
        OrderReport[] reports =
        [
            new(Guid.NewGuid(), "Iryna Bondar", 1500m, "Paid", 2),
            new(Guid.NewGuid(), "Maksym Tkachenko", 800m, "Created", 1)
        ];

        await store.SaveAsync(reports);
        var loaded = await store.LoadAsync();

        Assert.Equal(reports, loaded);
    }

    [Fact]
    public async Task LoadAsync_WhenFileIsMissing_ThrowsFileNotFoundException()
    {
        var store = new JsonOrderReportStore(Path.Combine(_directory, "missing.json"));

        await Assert.ThrowsAsync<FileNotFoundException>(() => store.LoadAsync());
    }

    [Theory]
    [InlineData("[{ \"orderId\": ")]
    [InlineData("null")]
    public async Task LoadAsync_WhenJsonIsInvalid_ThrowsJsonException(string content)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "corrupted.json");
        await File.WriteAllTextAsync(path, content);

        await Assert.ThrowsAnyAsync<JsonException>(() => new JsonOrderReportStore(path).LoadAsync());
    }

    [Fact]
    public void OrderReport_From_TakesCurrentOrderValues()
    {
        var order = new Order(new Customer { Name = "Olena Shevchuk", Email = "olena@example.com" });
        order.AddItem(new Product("Mouse", 800m), 2);
        order.AddItem(new Product("USB-C Cable", 350m), 1);

        var report = OrderReport.From(order);

        Assert.Equal(new OrderReport(order.Id, "Olena Shevchuk", 1950m, "Created", 2), report);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
