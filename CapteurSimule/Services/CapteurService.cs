using CapteurSimule.Models;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using System.Text;
using System.Text.Json;

namespace CapteurSimule.Services;

public class CapteurService
{
    private const string BROKER_HOST = "localhost";
    private const int BROKER_PORT = 8883;
    private const int INTERVALLE_MS = 3000;
    private const int NB_PLACES = 10;

    private readonly IMqttClient _client;
    private readonly Random _random = new();
    private readonly string _clientId;
    private readonly Dictionary<string, string> _etatsPlaces = new();

    public CapteurService()
    {
        _clientId = $"capteur-simulateur-{Guid.NewGuid():N}"[..20];
        var factory = new MqttFactory();
        _client = factory.CreateMqttClient();
        InitialiserEtats();
    }

    private void InitialiserEtats()
    {
        for (int i = 1; i <= NB_PLACES; i++)
            _etatsPlaces[$"A{i}"] = "libre";
    }

public async Task ConnecterAsync(CancellationToken ct)
{
    var options = new MqttClientOptionsBuilder()
        .WithTcpServer(BROKER_HOST, BROKER_PORT)
        .WithClientId(_clientId)
        .WithCleanSession(true)
        .WithKeepAlivePeriod(TimeSpan.FromSeconds(30))
        .WithTlsOptions(o =>
        {
            o.UseTls(true);
            o.WithCertificateValidationHandler(_ => true); // DEV ONLY
        })
        .Build();

    _client.ConnectedAsync += e =>
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] CONNECTÉ AU BROKER MQTT");
        Console.ResetColor();
        return Task.CompletedTask;
    };

    _client.DisconnectedAsync += async e =>
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n[{DateTime.Now:HH:mm:ss}] BROKER UNAVAILABLE...");
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Reconnexion dans 5s...");
        Console.ResetColor();

        await Task.Delay(5000, ct);

        try
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Tentative de reconnexion...");
            Console.ResetColor();

            await _client.ConnectAsync(options, ct);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] RECONNECTÉ AVEC SUCCÈS !");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Reconnect échouée: {ex.Message}");
            Console.ResetColor();
        }
    };

    int attempt = 1;

    while (!ct.IsCancellationRequested)
    {
        try
        {
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Tentative connexion {attempt}...");
            await _client.ConnectAsync(options, ct);
            break;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Connexion échouée: {ex.Message}");
            Console.ResetColor();

            attempt++;
            await Task.Delay(5000, ct);
        }
    }
}
public async Task DemarrerPublicationAsync(CancellationToken ct)
{
    var rng = new Random();
    int tickCo2 = 0;

    while (!ct.IsCancellationRequested)
    {
        if (!_client.IsConnected)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Broker unavailable...");
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Waiting reconnection...");
            Console.ResetColor();

            await Task.Delay(3000, ct);
            continue;
        }

        var placeId = rng.Next(1, 11);
        var occupee = rng.Next(0, 2) == 1;

        var payload = JsonSerializer.Serialize(new
        {
            placeId,
            estOccupee = occupee,
            timestamp = DateTime.UtcNow
        });

        try
        {
            await _client.PublishAsync(new MqttApplicationMessageBuilder()
                .WithTopic($"parking/places/{placeId}/etat")
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build(), ct);

            Console.WriteLine($"[Place] {placeId} → {(occupee ? "OCCUPEE" : "LIBRE")}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Publish error: {ex.Message}");
        }

        tickCo2++;

        if (tickCo2 >= 2)
        {
            tickCo2 = 0;

            var co2Payload = JsonSerializer.Serialize(new
            {
                co2Ppm = rng.Next(350, 1500),
                temperature = Math.Round(18 + rng.NextDouble() * 10, 1),
                timestamp = DateTime.UtcNow
            });

            try
            {
                await _client.PublishAsync(new MqttApplicationMessageBuilder()
                    .WithTopic("parking/qualite/co2")
                    .WithPayload(co2Payload)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                    .Build(), ct);

                Console.WriteLine($"[CO2] {co2Payload}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CO2 publish error: {ex.Message}");
            }
        }

        await Task.Delay(3000, ct);
    }
}    private async Task PublierEtatAsync(string placeId, PlaceEtat etat, CancellationToken ct)
    {
        if (!_client.IsConnected) return;

        string json = JsonSerializer.Serialize(etat, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        });

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"parking/places/{placeId}/etat")
            .WithPayload(Encoding.UTF8.GetBytes(json))
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithRetainFlag(true)
            .Build();

        await _client.PublishAsync(message, ct);
    }

    private async Task PublierStatistiquesAsync(CancellationToken ct)
    {
        int nbOccupees = _etatsPlaces.Values.Count(e => e == "occupee");
        int nbLibres = _etatsPlaces.Values.Count(e => e == "libre");

        var stats = new
        {
            timestamp = DateTime.UtcNow.ToString("o"),
            total = _etatsPlaces.Count,
            occupees = nbOccupees,
            libres = nbLibres,
            tauxOccupation = Math.Round((double)nbOccupees / _etatsPlaces.Count * 100, 1),
        };

        var msg = new MqttApplicationMessageBuilder()
            .WithTopic("parking/statistiques/resume")
            .WithPayload(JsonSerializer.Serialize(stats))
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtMostOnce)
            .WithRetainFlag(true)
            .Build();

        await _client.PublishAsync(msg, ct);
    }

    private async Task VerifierAlerteCapaciteAsync(CancellationToken ct)
    {
        double taux = (double)_etatsPlaces.Values.Count(e => e == "occupee")
                      / _etatsPlaces.Count * 100;

        if (taux >= 90.0)
        {
            var alerte = new
            {
                niveau = "CRITIQUE",
                message = "Capacite maximale presque atteinte",
                taux = taux,
                timestamp = DateTime.UtcNow.ToString("o"),
            };

            var msg = new MqttApplicationMessageBuilder()
                .WithTopic("parking/alertes/capacite")
                .WithPayload(JsonSerializer.Serialize(alerte))
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.ExactlyOnce)
                .Build();

            await _client.PublishAsync(msg, ct);

            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine($"[ALERTE] Taux occupation : {taux:F1}% — Message QoS2 envoye");
            Console.ResetColor();
        }
    }

    private void AfficherEtat(PlaceEtat etat)
    {
        Console.ForegroundColor = etat.Etat == "libre" ? ConsoleColor.Green : ConsoleColor.Red;
        Console.Write($" [{DateTime.Now:HH:mm:ss}] ");
        Console.Write($"Place {etat.PlaceId,-4} → {etat.Etat,-8}");
        Console.ResetColor();
        Console.WriteLine($" Batt:{etat.NiveauBatterie}% RSSI:{etat.Rssi}dBm");
    }

    public async Task ArretAsync()
    {
        if (_client.IsConnected)
            await _client.DisconnectAsync();
    }
}