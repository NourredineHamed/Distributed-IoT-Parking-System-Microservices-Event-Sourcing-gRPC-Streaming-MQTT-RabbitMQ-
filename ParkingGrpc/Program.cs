using ParkingGrpc.Services;
using ParkingConsole.Repositories;

// Alias pour éviter le conflit
using IPlaceServiceMetier = ParkingConsole.Services.IPlaceService;
using PlaceServiceImpl = ParkingConsole.Services.PlaceService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();

// NOUVEAU — service d'événements
builder.Services.AddSingleton<PlaceEventService>();

// Repositories
builder.Services.AddSingleton<IPlaceRepository, PlaceRepository>();
builder.Services.AddSingleton<ICapteurRepository, CapteurRepository>();
builder.Services.AddSingleton<IEvenementRepository, EvenementRepository>();

// Service métier
builder.Services.AddScoped<IPlaceServiceMetier, PlaceServiceImpl>();

var app = builder.Build();

app.MapGrpcService<PlaceGrpcService>();
app.MapGet("/", () => "Serveur gRPC Streaming actif !");

Console.WriteLine("🚀 Serveur gRPC Streaming démarré !");
Console.WriteLine("📡 Écoute sur : http://localhost:50051");

app.Run();