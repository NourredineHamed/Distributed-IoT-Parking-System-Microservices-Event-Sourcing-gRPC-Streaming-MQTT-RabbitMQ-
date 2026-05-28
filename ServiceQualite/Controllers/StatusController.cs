using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/qualite")]
public class StatusController : ControllerBase
{
    private readonly string _serviceName;

    public StatusController(IConfiguration config)
    {
        _serviceName = config["ServiceName"] ?? "Service inconnu";
    }

    [HttpGet("status")]
    public IActionResult Get() =>
        Ok(new { Service = _serviceName, Status = "OK", Heure = DateTime.UtcNow });
}