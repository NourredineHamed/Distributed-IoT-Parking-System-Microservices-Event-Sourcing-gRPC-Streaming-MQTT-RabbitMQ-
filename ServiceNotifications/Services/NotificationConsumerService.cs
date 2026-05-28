using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using ServiceNotifications.Models;

namespace ServiceNotifications.Services;

public class NotificationConsumerService : IHostedService, IDisposable
{
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly INotificationRepository _repo;
    private readonly ILogger<NotificationConsumerService> _logger;
    private readonly IConfiguration _config;
    private const string ExchangeName = "parking.alertes";
    private const string QueueName = "notifications.parking";

    public NotificationConsumerService(
        INotificationRepository repo,
        ILogger<NotificationConsumerService> logger,
        IConfiguration config)
    {
        _repo = repo;
        _logger = logger;
        _config = config;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var host = _config["RabbitMq:Host"] ?? "localhost";
            var factory = new ConnectionFactory { HostName = host };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await _channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType.Fanout,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: QueueName,
                exchange: ExchangeName,
                routingKey: "",
                cancellationToken: cancellationToken);

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (_, ea) =>
            {
                var body = Encoding.UTF8.GetString(ea.Body.ToArray());
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var alerte = JsonSerializer.Deserialize<AlerteMessage>(body, opts);

                if (alerte is not null)
                {
                    _repo.AjouterNotification(alerte);
                    _logger.LogWarning("[Notif] Alerte reçue : {Taux}% occupation",
                        alerte.TauxOccupation);
                }

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            };

            await _channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: cancellationToken);

            _logger.LogInformation("[Notif] En écoute sur l'exchange '{Ex}'", ExchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Notif] Erreur de connexion RabbitMQ");
        }
    }

    public async Task StopAsync(CancellationToken ct)
    {
        if (_channel?.IsOpen == true)
            await _channel.CloseAsync(ct);
        if (_connection?.IsOpen == true)
            await _connection.CloseAsync(ct);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}