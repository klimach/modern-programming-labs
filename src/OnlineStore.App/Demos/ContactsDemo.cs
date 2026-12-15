using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using OnlineStore.Application.Contacts;
using OnlineStore.Infrastructure.Http;

namespace OnlineStore.App.Demos;

public static class ContactsDemo
{
    private static readonly int[] ContactIds = [1, 2, 3];

    public static async Task RunAsync(IConfiguration configuration)
    {
        var baseUrl = configuration["ExternalApi:BaseUrl"]
            ?? throw new InvalidOperationException("ExternalApi:BaseUrl is not configured.");
        var timeout = TimeSpan.FromSeconds(int.TryParse(configuration["ExternalApi:TimeoutSeconds"], out var seconds) ? seconds : 10);

        using var httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
        var client = new ExternalContactsClient(httpClient);

        Console.WriteLine();
        Console.WriteLine("Контакти покупців (demo data from JSONPlaceholder)");
        Console.WriteLine("Loading external contacts...");

        await TryRunAsync(timeout, async token =>
        {
            var users = await Task.WhenAll(ContactIds.Select(id => client.GetUserAsync(id, token)));

            // Measured after the first batch, so both runs reuse the already opened connection.
            var stopwatch = Stopwatch.StartNew();
            foreach (var id in ContactIds)
            {
                await client.GetUserAsync(id, token);
            }
            var sequential = stopwatch.Elapsed;

            stopwatch.Restart();
            await Task.WhenAll(ContactIds.Select(id => client.GetUserAsync(id, token)));
            var concurrent = stopwatch.Elapsed;

            Console.WriteLine($"Received: {users.Count(user => user is not null)}");
            foreach (var user in users.OfType<ExternalUser>())
            {
                Console.WriteLine($"{user.Id} | {user.Name} | {user.Email}");
            }

            Console.WriteLine($"Sequential: {sequential.TotalMilliseconds:0} ms, Task.WhenAll: {concurrent.TotalMilliseconds:0} ms");
        });

        Console.WriteLine();
        Console.WriteLine("Error handling:");

        await TryRunAsync(timeout, async token =>
        {
            var user = await client.GetUserAsync(999, token);
            Console.WriteLine($"  User 999: {(user is null ? "not found" : user.Name)}");
        });

        using var unreachableClient = new HttpClient { BaseAddress = new Uri("https://jsonplaceholder.invalid/") };
        await TryRunAsync(timeout, async token =>
            await new ExternalContactsClient(unreachableClient).GetUserAsync(1, token));

        await TryRunAsync(TimeSpan.FromMilliseconds(1), async token =>
            await client.GetUserAsync(1, token));
    }

    private static async Task TryRunAsync(TimeSpan timeout, Func<CancellationToken, Task> action)
    {
        using var cts = new CancellationTokenSource(timeout);

        try
        {
            await action(cts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"  Error: request was cancelled after {timeout.TotalMilliseconds:0} ms timeout.");
        }
        catch (HttpRequestException exception)
        {
            Console.WriteLine($"  Error: HTTP request failed: {exception.Message}");
        }
        catch (JsonException)
        {
            Console.WriteLine("  Error: response contains invalid JSON.");
        }
    }
}
