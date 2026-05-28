using Microsoft.AspNetCore.Mvc;
using ServiceNotifications.Services;

namespace ServiceNotifications.Controllers;

[ApiController]
[Route("api/notif")]
public class NotificationController : ControllerBase
{
    private readonly INotificationRepository _repo;

    public NotificationController(INotificationRepository repo) => _repo = repo;

    [HttpGet]
    public IActionResult GetAll() => Ok(_repo.GetTout());
}