using ApiGateway.Middleware;
using ApiGateway.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient<ProxyService>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        // Ne pas suivre les redirections HTTP → HTTPS automatiques
        AllowAutoRedirect = false
    });
builder.Services.AddSingleton<JwtService>();       // ← Nouveau
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "API Gateway — Parking IoT", Version = "v1" });

    // ✅ Bouton Authorize JWT dans Swagger
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Entrez votre token JWT (sans 'Bearer ')"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
        }] = Array.Empty<string>()
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// ── Pipeline (ordre critique) ──────────────────────────────────────
app.UseMiddleware<RateLimitingMiddleware>();
app.UseMiddleware<JwtAuthenticationMiddleware>();  // ← Remplace AuthenticationMiddleware
app.MapControllers();

app.Run();