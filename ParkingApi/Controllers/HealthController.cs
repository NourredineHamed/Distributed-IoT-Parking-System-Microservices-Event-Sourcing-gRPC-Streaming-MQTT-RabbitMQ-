using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ParkingApi.Models;

namespace ParkingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;
    private readonly ILogger<HealthController> _logger;

    public HealthController(
        HealthCheckService healthCheckService,
        ILogger<HealthController> logger)
    {
        _healthCheckService = healthCheckService;
        _logger = logger;
    }

    /// <summary>Vérifie l'état de santé détaillé de l'API</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApiResponse<object>>> GetHealth()
    {
        _logger.LogInformation("GET /api/health - Vérification de l'état de santé");

        var healthReport = await _healthCheckService.CheckHealthAsync();

        var response = new
        {
            status = healthReport.Status.ToString(),
            duration = healthReport.TotalDuration.TotalMilliseconds,
            checks = healthReport.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                duration = entry.Value.Duration.TotalMilliseconds,
                exception = entry.Value.Exception?.Message
            }),
            timestamp = DateTime.UtcNow
        };

        if (healthReport.Status == HealthStatus.Healthy)
            return Ok(ApiResponse<object>.SuccessResponse(response, "API en bonne santé"));

        return StatusCode(StatusCodes.Status503ServiceUnavailable,
            ApiResponse<object>.ErrorResponse("API dégradée ou non disponible"));
    }

    /// <summary>Ping — vérifie que l'API répond</summary>
    [HttpGet("ping")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<object>> Ping()
    {
        return Ok(ApiResponse<object>.SuccessResponse(
            new { message = "pong", timestamp = DateTime.UtcNow },
            "API opérationnelle"
        ));
    }
}