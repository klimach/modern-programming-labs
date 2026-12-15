using OnlineStore.Application.Notifications;

namespace OnlineStore.Infrastructure.Notifications;

public sealed class ConsoleNotificationService : INotificationService
{
    public void Notify(string recipient, string message) =>
        Console.WriteLine($"  [notification to {recipient}] {message}");
}
