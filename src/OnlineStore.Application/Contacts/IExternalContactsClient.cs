namespace OnlineStore.Application.Contacts;

public interface IExternalContactsClient
{
    Task<ExternalUser?> GetUserAsync(int id, CancellationToken token);
}
