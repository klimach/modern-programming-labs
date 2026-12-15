using System.Net;
using System.Net.Http.Json;
using OnlineStore.Application.Contacts;

namespace OnlineStore.Infrastructure.Http;

public sealed class ExternalContactsClient(HttpClient httpClient) : IExternalContactsClient
{
    public async Task<ExternalUser?> GetUserAsync(int id, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        using var response = await httpClient.GetAsync($"users/{id}", token);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ExternalUser>(token);
    }
}
