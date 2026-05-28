using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ParkingRabbitMQ.Models;

public class ConsommateurNotifications
{
    private const string EXCHANGE_NAME = "parking.events.fanout";
    private const string QUEUE_NAME = "notifications.queue";

    public static async Task RunAsync()
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        using var connection = await factory.CreateConnectionAsync();
        using var channel = await connection.CreateChannelAsync();

        await channel.ExchangeDeclareAsync(exchange: EXCHANGE_NAME, type: ExchangeType.Fanout, durable: true);
        await channel.QueueDeclareAsync(queue: QUEUE_NAME, durable: true, exclusive: false, autoDelete: false, arguments: null);
        await channel.QueueBindAsync(queue: QUEUE_NAME, exchange: EXCHANGE_NAME, routingKey: "");

        Console.WriteLine("[🔔 Notifications] En attente d'événements...");
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var evt = JsonSerializer.Deserialize<EvenementParking>(
                Encoding.UTF8.GetString(ea.Body.ToArray()),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (evt?.Type == "PlaceOccupee")
                Console.WriteLine($"  [🔔 NOTIF] ⚠️  Alerte : Place {evt.PlaceId} OCCUPÉE");
            else
                Console.WriteLine($"  [🔔 NOTIF] ✅  Place {evt?.PlaceId} est LIBRE");

            await channel.BasicAckAsync(ea.DeliveryTag, false);
        };
        await channel.BasicConsumeAsync(QUEUE_NAME, autoAck: false, consumer: consumer);
        Console.ReadLine();
    }
}