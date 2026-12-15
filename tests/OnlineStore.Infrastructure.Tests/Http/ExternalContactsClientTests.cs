using System.Net;
using System.Text;
using OnlineStore.Application.Contacts;
using OnlineStore.Infrastructure.Http;

namespace OnlineStore.Infrastructure.Tests.Http;

public class ExternalContactsClientTests
{
    [Fact]
    public async Task GetUserAsync_ReturnsUserFromJson()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{ "id": 1, "name": "Leanne Graham", "email": "Sincere@april.biz", "phone": "1-770" }""");
        var client = CreateClient(handler);

        var user = await client.GetUserAsync(1, CancellationToken.None);

        Assert.Equal(new ExternalUser(1, "Leanne Graham", "Sincere@april.biz"), user);
        Assert.Equal("https://api.test/users/1", handler.RequestedUri?.ToString());
    }

    [Fact]
    public async Task GetUserAsync_WhenNotFound_ReturnsNull()
    {
        var client = CreateClient(new FakeHandler(HttpStatusCode.NotFound, "{}"));

        Assert.Null(await client.GetUserAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task GetUserAsync_WhenServerFails_ThrowsHttpRequestException()
    {
        var client = CreateClient(new FakeHandler(HttpStatusCode.InternalServerError, ""));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetUserAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task GetUserAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        var client = CreateClient(new FakeHandler(HttpStatusCode.OK, "{}"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetUserAsync(1, new CancellationToken(canceled: true)));
    }

    private static ExternalContactsClient CreateClient(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

    private sealed class FakeHandler(HttpStatusCode statusCode, string content) : HttpMessageHandler
    {
        public Uri? RequestedUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestedUri = request.RequestUri;

            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            });
        }
    }
}
