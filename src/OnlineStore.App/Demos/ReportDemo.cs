using System.Text.Json;
using Microsoft.Extensions.Configuration;
using OnlineStore.Application.Reports;
using OnlineStore.Domain.Entities;
using OnlineStore.Infrastructure.Reports;

namespace OnlineStore.App.Demos;

public static class ReportDemo
{
    public static async Task RunAsync(IConfiguration configuration, IEnumerable<Order> orders)
    {
        var relativePath = configuration["Storage:FilePath"]
            ?? throw new InvalidOperationException("Storage:FilePath is not configured.");
        var writeIndented = !bool.TryParse(configuration["Storage:WriteIndented"], out var indented) || indented;
        var filePath = Path.Combine(AppContext.BaseDirectory, relativePath);

        var store = new JsonOrderReportStore(filePath, writeIndented);
        var reports = orders.Select(OrderReport.From).ToList();

        Console.WriteLine();
        Console.WriteLine("Order report:");

        await store.SaveAsync(reports);
        Console.WriteLine($"  Saved {reports.Count} records to {filePath}");

        var loaded = await TryLoadAsync(store);

        if (loaded is not null)
        {
            foreach (var report in loaded)
            {
                Console.WriteLine($"  {report.OrderId} | {report.CustomerName,-18} | {report.Status,-9} | items: {report.ItemsCount} | {report.Total,10:0.00} UAH");
            }

            Console.WriteLine($"  Orders: {loaded.Count}, total: {loaded.Sum(report => report.Total):0.00} UAH");
        }

        var dataDirectory = Path.GetDirectoryName(filePath)!;
        var missingFile = Path.Combine(dataDirectory, "missing-report.json");
        var corruptedFile = Path.Combine(dataDirectory, "corrupted-report.json");
        await File.WriteAllTextAsync(corruptedFile, "[{ \"orderId\": ");

        Console.WriteLine();
        Console.WriteLine("Reading a missing file:");
        await TryLoadAsync(new JsonOrderReportStore(missingFile));

        Console.WriteLine("Reading a corrupted file:");
        await TryLoadAsync(new JsonOrderReportStore(corruptedFile));
    }

    private static async Task<IReadOnlyList<OrderReport>?> TryLoadAsync(JsonOrderReportStore store)
    {
        try
        {
            return await store.LoadAsync();
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine($"  Error: file {store.FilePath} was not found.");
        }
        catch (JsonException exception)
        {
            Console.WriteLine($"  Error: file {store.FilePath} contains invalid JSON ({exception.Message.Split('.')[0]}).");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"  Error: cannot read {store.FilePath}: {exception.Message}");
        }

        return null;
    }
}
