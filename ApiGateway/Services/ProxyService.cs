namespace ApiGateway.Services;

public class ProxyService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProxyService> _logger;
    private readonly Dictionary<string, string> _routes;

    public ProxyService(
        HttpClient httpClient,
        ILogger<ProxyService> logger,
        IConfiguration config)
    {
        _httpClient = httpClient;
        _logger = logger;
        _routes = config.GetSection("Gateway:Routes")
                            .Get<Dictionary<string, string>>() ?? new();
    }

    /// <summary>
    /// Résout l'URL cible : /api/places/libres → http://localhost:5001/api/places/libres
    /// </summary>
    public string? ResolveTarget(string path)
    {
        foreach (var (prefix, baseUrl) in _routes)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return baseUrl + path;
        }
        return null;
    }

    /// <summary>
    /// Transfère la requête vers le microservice cible et retourne la réponse.
    /// </summary>
    public async Task<HttpResponseMessage> ForwardAsync(
        HttpRequest incomingRequest,
        string targetUrl,
        CancellationToken ct = default)
    {
        var outgoing = new HttpRequestMessage
        {
            Method = new HttpMethod(incomingRequest.Method),
            RequestUri = new Uri(targetUrl)
        };

        // Copier les headers (sauf Host et X-Api-Key)
        foreach (var header in incomingRequest.Headers)
        {
            if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase)) continue;
            if (header.Key.Equals("X-Api-Key", StringComparison.OrdinalIgnoreCase)) continue;
            outgoing.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }

        // Copier le corps pour POST/PUT/PATCH
        if (incomingRequest.ContentLength > 0 || incomingRequest.Headers.ContainsKey("Transfer-Encoding"))
        {
            outgoing.Content = new StreamContent(incomingRequest.Body);
            if (incomingRequest.ContentType is not null)
                outgoing.Content.Headers.ContentType =
                    System.Net.Http.Headers.MediaTypeHeaderValue.Parse(incomingRequest.ContentType);
        }

        _logger.LogInformation(
            "[Proxy] {Method} {Source} -> {Target}",
            incomingRequest.Method, incomingRequest.Path, targetUrl);

        return await _httpClient.SendAsync(outgoing, ct);
    }
}