using ServiceNotifications.Models;

namespace ServiceNotifications.Services;

public class NotificationRepository : INotificationRepository
{
    private readonly object _lock = new();
    private readonly List<AlerteMessage> _alertes = new();

    public void AjouterNotification(AlerteMessage alerte)
    {
        lock (_lock) _alertes.Add(alerte);
    }

    public IEnumerable<AlerteMessage> GetTout()
    {
        lock (_lock) return _alertes.ToList();
    }
}