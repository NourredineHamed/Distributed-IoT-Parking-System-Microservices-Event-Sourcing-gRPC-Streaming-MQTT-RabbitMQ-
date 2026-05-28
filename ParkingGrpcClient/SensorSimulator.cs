using Grpc.Net.Client;
using ParkingGrpc.Protos;

namespace ParkingGrpcClient;

public class SensorSimulator
{
    public static async Task RunAsync(GrpcChannel channel)
    {
        Console.WriteLine("\n╔══════════════════════════════════════════════╗");
        Console.WriteLine("║    CLIENT STREAMING - Simulation Capteur     ║");
        Console.WriteLine("╚══════════════════════════════════════════════╝\n");

        var client = new PlaceService.PlaceServiceClient(channel);
        Console.WriteLine("📡 Simulation d'un capteur envoyant des données...\n");

        using var call = client.UploadSensorData();
        var random = new Random();
        int messageCount = 20;

        Console.WriteLine($"Envoi de {messageCount} mesures...\n");

        for (int i = 0; i < messageCount; i++)
        {
            int placeId = random.Next(1, 13);
            double value = random.NextDouble();

            await call.RequestStream.WriteAsync(new SensorData
            {
                SensorId = placeId,
                PlaceId = placeId,
                Value = value,
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            });

            string status = value >= 0.5 ? "DÉTECTÉ (occupée)" : "RIEN (libre)";
            Console.WriteLine($"📤 Message {i + 1}/{messageCount} : Capteur {placeId}, Place {placeId}, Valeur {value:F2} → {status}");
            await Task.Delay(100);
        }

        await call.RequestStream.CompleteAsync();
        Console.WriteLine("\n✅ Tous les messages envoyés. En attente du résumé...\n");

        var summary = await call.ResponseAsync;

        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");
        Console.WriteLine("📊 RÉSUMÉ :");
        Console.WriteLine($"  Messages traités   : {summary.TotalMessages}");
        Console.WriteLine($"  Places mises à jour: {summary.PlacesUpdated}");
        Console.WriteLine($"  Début              : {summary.StartTime}");
        Console.WriteLine($"  Fin                : {summary.EndTime}");
        Console.WriteLine($"  Statut             : {(summary.Success ? "✅ Succès" : "❌ Échec")}");
        Console.WriteLine($"  Message            : {summary.Message}");
    }
}