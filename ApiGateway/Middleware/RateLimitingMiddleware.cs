namespace ApiGateway.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly int _maxRequests;

    private readonly Dictionary<string, (int Count, DateTime WindowStart)> _counters = new();
    private readonly object _lock = new();

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger,
        IConfiguration config)
    {
        _next = next;
        _logger = logger;
        _maxRequests = config.GetValue<int>("Gateway:RateLimit:MaxRequestsPerMinute", 20);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // ✅ AJOUT : Laisser passer Swagger et Health sans rate limiting
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // Identifier le client (token ou IP)
        var clientId = context.Request.Headers.TryGetValue("X-Api-Key", out var key)
            ? key.ToString()
            : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        lock (_lock)
        {
            var now = DateTime.UtcNow;

            if (_counters.TryGetValue(clientId, out var entry))
            {
                if ((now - entry.WindowStart).TotalSeconds >= 60)
                {
                    _counters[clientId] = (1, now);
                }
                else if (entry.Count >= _maxRequests)
                {
                    _logger.LogWarning(
                        "[RateLimit] Client {ClientId} bloqué : {Count}/{Max} req/min",
                        clientId, entry.Count, _maxRequests);

                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.Headers["Retry-After"] = "60";
                    context.Response.WriteAsJsonAsync(new
                    {
                        Error = "Trop de requêtes",
                        RetryAfterSeconds = 60,
                        LimiteParMinute = _maxRequests
                    }).GetAwaiter().GetResult();
                    return;
                }
                else
                {
                    _counters[clientId] = (entry.Count + 1, entry.WindowStart);
                }
            }
            else
            {
                _counters[clientId] = (1, now);
            }
        }

        await _next(context);
    }
}