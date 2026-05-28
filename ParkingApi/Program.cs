using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ParkingApi.Configuration;
using ParkingApi.Controllers;
using ParkingApi.Exceptions;
using ParkingApi.HealthChecks;
using ParkingApi.Middleware;
using ParkingApi.Models;
using ParkingConsole.Models;
using ParkingConsole.Repositories;
using ParkingConsole.Services;
using System.Collections;
using System.Reflection;
using System.Reflection.Metadata;
using static System.Net.Mime.MediaTypeNames;

var builder = WebApplication.CreateBuilder(args);

// ── Configuration ──────────────────────────────────────────────
builder.Services.Configure<ParkingSettings>(
    builder.Configuration.GetSection(ParkingSettings.SectionName)
);

// ── Services ───────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Repositories (Singleton)
builder.Services.AddSingleton<IPlaceRepository, PlaceRepository>();
builder.Services.AddSingleton<ICapteurRepository, CapteurRepository>();
builder.Services.AddSingleton<IEvenementRepository, EvenementRepository>();

// Service métier (Scoped)
builder.Services.AddScoped<IPlaceService, PlaceService>();

// Health Checks
builder.Services.AddHealthChecks()
    .AddCheck<PlaceRepositoryHealthCheck>(
        "place_repository",
        failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded,
        tags: new[] { "ready", "db" }
    );

// ── Build ──────────────────────────────────────────────────────
var app = builder.Build();

// ── Pipeline ───────────────────────────────────────────────────
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

Console.WriteLine("🚀 API Parking Intelligent démarrée !");
Console.WriteLine("📖 Swagger : https://localhost:7XXX/swagger");
Console.WriteLine("❤️  Health  : https://localhost:7XXX/health");

app.Run();