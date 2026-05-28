using System.Text;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;
using ServiceQualite.Models;

namespace ServiceQualite.Services;

public class MqttQualiteService : IHostedService, IAsyncDisposable
{
    private readonly IQualiteRepository _repo;
    private readonly ILogger<MqttQualiteService> _logger;
    private IMqttClient? _client;

    public MqttQualiteService(IQualiteRepository repo, ILogger<MqttQualiteService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var factory = new MqttFactory();
        _client = factory.CreateMqttClient();
        _client.ApplicationMessageReceivedAsync += OnMessageAsync;

        var options = new MqttClientOptionsBuilder()
            .WithClientId("service-qualite-001")
            .WithTcpServer("localhost", 8883)
            .WithCleanSession(true)
            .WithTlsOptions(o =>
    {
        o.UseTls(true);

        // Accept local self-signed certificates
        o.WithCertificateValidationHandler(_ => true);
    })
            .Build();

        await _client.ConnectAsync(options, cancellationToken);
        _logger.LogInformation("[MQTT Qualite] Connecté au broker");

        var sub = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic("parking/qualite/co2")
                .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce))
            .Build();

        await _client.SubscribeAsync(sub, cancellationToken);
        _logger.LogInformation("[MQTT Qualite] Abonné à parking/qualite/co2");
    }

    private Task OnMessageAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        var payload = Encoding.UTF8.GetString(args.ApplicationMessage.PayloadSegment);
        try
        {
            var mesure = JsonSerializer.Deserialize<DonneesQualite>(payload,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (mesure is not null)
            {
                _repo.AjouterMesure(mesure);
                _logger.LogInformation("[MQTT Qualite] CO2: {Co2} ppm — {Niveau}",
                    mesure.Co2Ppm, mesure.Niveau);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[MQTT Qualite] Erreur parsing JSON");
        }
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken ct)
    {
        if (_client?.IsConnected == true)
            await _client.DisconnectAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        await Task.CompletedTask;
    }
}