using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
public class GatewayController : ControllerBase
{
    private readonly ProxyService _proxy;
    private readonly ILogger<GatewayController> _logger;

    public GatewayController(ProxyService proxy, ILogger<GatewayController> logger)
    {
        _proxy = proxy;
        _logger = logger;
    }

    [HttpGet("api/{**path}")]
    public Task<IActionResult> Get(string path) => ProxyAll(path);

    [HttpPost("api/{**path}")]
    public Task<IActionResult> Post(string path) => ProxyAll(path);

    [HttpPut("api/{**path}")]
    public Task<IActionResult> Put(string path) => ProxyAll(path);

    [HttpDelete("api/{**path}")]
    public Task<IActionResult> Delete(string path) => ProxyAll(path);

    private async Task<IActionResult> ProxyAll(string path)
    {
        var fullPath = "/api/" + path;
        if (Request.QueryString.HasValue)
            fullPath += Request.QueryString.Value;

        var targetUrl = _proxy.ResolveTarget(fullPath);
        if (targetUrl is null)
        {
            _logger.LogWarning("[Gateway] Route inconnue : {Path}", fullPath);
            return NotFound(new { Error = $"Aucun service configuré pour : {fullPath}" });
        }

        try
        {
            var response = await _proxy.ForwardAsync(Request, targetUrl);

            // ✅ Suivre la redirection manuellement si 307/301/302
            if ((int)response.StatusCode is 301 or 302 or 307 or 308)
            {
                var location = response.Headers.Location?.ToString();
                _logger.LogWarning("[Gateway] Redirection {Status} vers {Location} — vérifier UseHttpsRedirection dans le microservice",
                    (int)response.StatusCode, location);

                // Retourner 502 explicatif plutôt que propager la redirection
                return StatusCode(502, new
                {
                    Error = "Le microservice redirige vers HTTPS — désactiver UseHttpsRedirection()",
                    Status = (int)response.StatusCode,
                    Location = location
                });
            }

            var bodyBytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.ToString()
                              ?? "application/json; charset=utf-8";

            _logger.LogInformation("[Gateway] Réponse {Status} — {Bytes} bytes",
                (int)response.StatusCode, bodyBytes.Length);

            Response.StatusCode = (int)response.StatusCode;
            return new FileContentResult(bodyBytes, contentType);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[Gateway] Microservice inaccessible : {Target}", targetUrl);
            return StatusCode(502, new { Error = "Microservice inaccessible", Detail = ex.Message });
        }
    }
    [HttpGet("/health")]
    public IActionResult Health() => Ok(new { Status = "Gateway OK", Heure = DateTime.UtcNow });
}