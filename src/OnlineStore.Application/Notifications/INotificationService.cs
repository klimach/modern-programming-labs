namespace OnlineStore.Application.Notifications;

public interface INotificationService
{
    void Notify(string recipient, string message);
}
