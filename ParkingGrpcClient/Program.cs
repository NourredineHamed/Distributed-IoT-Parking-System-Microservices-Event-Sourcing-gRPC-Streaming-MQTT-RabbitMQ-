using Grpc.Net.Client;
using ParkingGrpc.Protos;
using ParkingGrpcClient;

Console.WriteLine("╔══════════════════════════════════════════╗");
Console.WriteLine("║    CLIENT gRPC - Parking Intelligent     ║");
Console.WriteLine("╚══════════════════════════════════════════╝\n");

// Connexion au serveur
var handler = new HttpClientHandler();
handler.ServerCertificateCustomValidationCallback =
    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
using var channel = GrpcChannel.ForAddress("http://localhost:50051",
    new GrpcChannelOptions { HttpHandler = handler });

Console.WriteLine("✅ Connexion au serveur gRPC établie\n");

Console.WriteLine("Choisissez un mode :");
Console.WriteLine("1. Tests unary (TP 5)");
Console.WriteLine("2. Server streaming (WatchPlaces)");
Console.WriteLine("3. Client streaming (Simulation capteur)");
Console.WriteLine("4. Bidirectionnel (Contrôle interactif)");
Console.WriteLine("5. Comparaison des 4 types");
Console.Write("\nVotre choix : ");
var choice = Console.ReadLine();

switch (choice)
{
    case "1":
        await RunUnaryTests(channel);
        break;
    case "2":
        await WatchPlacesClient.RunAsync(channel);
        break;
    case "3":
        await SensorSimulator.RunAsync(channel);
        break;
    case "4":
        await InteractiveControl.RunAsync(channel);
        break;
    case "5":
        await StreamingComparison.RunAsync(channel);
        break;
    default:
        Console.WriteLine("Choix invalide");
        break;
}

// ── Tests unary du TP 5 ────────────────────────────────────────
async Task RunUnaryTests(GrpcChannel ch)
{
    var client = new PlaceService.PlaceServiceClient(ch);

    Console.WriteLine("\n━━━ Test 1 : GetAllPlaces ━━━\n");
    var allPlaces = await client.GetAllPlacesAsync(new Empty());
    Console.WriteLine($"Nombre de places : {allPlaces.Places.Count}");
    foreach (var p in allPlaces.Places)
        Console.WriteLine($"  Place n°{p.Numero} | Étage {p.Etage} | {(p.EstOccupee ? "OCCUPÉE" : "LIBRE  ")}");

    Console.WriteLine("\n━━━ Test 2 : GetPlace ID 1 ━━━\n");
    var resp = await client.GetPlaceAsync(new PlaceRequest { Id = 1 });
    Console.WriteLine(resp.Success ? $"✅ Place n°{resp.Place.Numero} — {resp.Message}" : $"❌ {resp.Message}");

    Console.WriteLine("\n━━━ Test 3 : GetPlace ID 999 ━━━\n");
    var resp999 = await client.GetPlaceAsync(new PlaceRequest { Id = 999 });
    Console.WriteLine(resp999.Success ? $"✅ {resp999.Message}" : $"❌ {resp999.Message}");

    Console.WriteLine("\n━━━ Test 4 : UpdatePlace occuper place 2 ━━━\n");
    var upd = await client.UpdatePlaceAsync(new UpdatePlaceRequest { Id = 2, EstOccupee = true });
    Console.WriteLine(upd.Success ? $"✅ {upd.Message}" : $"❌ {upd.Message}");

    Console.WriteLine("\n━━━ Test 5 : GetStats ━━━\n");
    var stats = await client.GetStatsAsync(new Empty());
    Console.WriteLine($"  Total: {stats.TotalPlaces} | Libres: {stats.PlacesLibres} | Taux: {stats.TauxOccupation:F1}%");

    Console.WriteLine("\n╔══════════════════════════════════════════╗");
    Console.WriteLine("║     Tests unary terminés avec succès !   ║");
    Console.WriteLine("╚══════════════════════════════════════════╝");
}