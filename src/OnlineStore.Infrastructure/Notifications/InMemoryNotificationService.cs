using OnlineStore.Application.Notifications;

namespace OnlineStore.Infrastructure.Notifications;

public sealed class InMemoryNotificationService : INotificationService
{
    private readonly List<Notification> _sent = [];

    public IReadOnlyList<Notification> Sent => _sent.AsReadOnly();

    public void Notify(string recipient, string message) => _sent.Add(new Notification(recipient, message));
}

public sealed record Notification(string Recipient, string Message);
