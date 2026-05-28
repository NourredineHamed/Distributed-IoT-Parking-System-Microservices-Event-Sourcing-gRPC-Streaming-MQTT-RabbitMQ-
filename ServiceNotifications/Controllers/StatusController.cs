using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/notif")]
public class StatusController : ControllerBase
{
    private readonly string _serviceName;

    public StatusController(IConfiguration config)
    {
        _serviceName = config["ServiceName"] ?? "Service inconnu";
    }

    [HttpGet("status")]  // ← /api/notif/status au lieu de /api/notif
    public IActionResult Get() =>
        Ok(new { Service = _serviceName, Status = "OK", Heure = DateTime.UtcNow });
}