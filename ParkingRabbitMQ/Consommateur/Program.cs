using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ParkingRabbitMQ.Models;

Console.WriteLine("Choisissez le mode :");
Console.WriteLine("  1 - Consommateur simple (queue directe)");
Console.WriteLine("  2 - Consommateur Historique (Fanout)");
Console.WriteLine("  3 - Consommateur Notifications (Fanout)");
Console.WriteLine("  4 - Consommateur Places (Topic parking.places.*) ← NOUVEAU");
Console.WriteLine("  5 - Consommateur Alertes (Topic parking.alertes.*) ← NOUVEAU");
Console.WriteLine("  6 - Consommateur Historique Topic (parking.#) ← NOUVEAU");
Console.Write("Votre choix : ");
var choix = Console.ReadLine();

var factory = new ConnectionFactory()
{
    HostName = "localhost",
    Port = 5672,
    UserName = "guest",
    Password = "guest"
};
using var connection = await factory.CreateConnectionAsync();
using var channel = await connection.CreateChannelAsync();

if (choix == "2")
{
    // ── Historique Fanout ──────────────────────────────────────────
    const string EXCHANGE = "parking.events.fanout";
    const string QUEUE = "historique.queue";

    await channel.ExchangeDeclareAsync(exchange: EXCHANGE,
        type: ExchangeType.Fanout, durable: true);
    await channel.QueueDeclareAsync(queue: QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    await channel.QueueBindAsync(queue: QUEUE, exchange: EXCHANGE, routingKey: "");

    Console.WriteLine("[📜 Historique] En attente d'événements...");
    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        var evt = JsonSerializer.Deserialize<EvenementParking>(
            Encoding.UTF8.GetString(ea.Body.ToArray()),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Console.WriteLine($"  [📜 HISTORIQUE] Archivé → {evt?.Type} Place {evt?.PlaceId} @ {evt?.Timestamp:HH:mm:ss}");
        await channel.BasicAckAsync(ea.DeliveryTag, false);
    };
    await channel.BasicConsumeAsync(QUEUE, autoAck: false, consumer: consumer);
}
else if (choix == "3")
{
    // ── Notifications Fanout ───────────────────────────────────────
    const string EXCHANGE = "parking.events.fanout";
    const string QUEUE = "notifications.queue";

    await channel.ExchangeDeclareAsync(exchange: EXCHANGE,
        type: ExchangeType.Fanout, durable: true);
    await channel.QueueDeclareAsync(queue: QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    await channel.QueueBindAsync(queue: QUEUE, exchange: EXCHANGE, routingKey: "");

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
    await channel.BasicConsumeAsync(QUEUE, autoAck: false, consumer: consumer);
}
else if (choix == "4")
{
    // ── Consommateur Topic Places (parking.places.*) ───────────────
    const string EXCHANGE = "parking.events.topic";
    const string QUEUE = "places.topic.queue";
    const string PATTERN = "parking.places.*";

    await channel.ExchangeDeclareAsync(EXCHANGE, ExchangeType.Topic, durable: true);
    await channel.QueueDeclareAsync(QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    await channel.QueueBindAsync(QUEUE, EXCHANGE, PATTERN);

    Console.WriteLine($"[🏪 Places] Abonné au pattern : {PATTERN}");
    Console.WriteLine("Reçoit : parking.places.occupee + parking.places.libree");
    Console.WriteLine("Ne reçoit PAS : parking.alertes.* ni parking.systeme.*\n");

    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        var rk = ea.RoutingKey;
        var evt = JsonSerializer.Deserialize<EvenementParking>(
            Encoding.UTF8.GetString(ea.Body.ToArray()),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var icone = evt?.Type == "PlaceOccupee" ? "🔴" : "🟢";
        Console.WriteLine($"  {icone} [PLACES] [{rk}] {evt?.Message}");
        await channel.BasicAckAsync(ea.DeliveryTag, false);
    };
    await channel.BasicConsumeAsync(QUEUE, autoAck: false, consumer: consumer);
}
else if (choix == "5")
{
    // ── Consommateur Topic Alertes (parking.alertes.*) ─────────────
    const string EXCHANGE = "parking.events.topic";
    const string QUEUE = "alertes.topic.queue";
    const string PATTERN = "parking.alertes.*";

    await channel.ExchangeDeclareAsync(EXCHANGE, ExchangeType.Topic, durable: true);
    await channel.QueueDeclareAsync(QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    await channel.QueueBindAsync(QUEUE, EXCHANGE, PATTERN);

    Console.WriteLine($"[🚨 Alertes] Abonné au pattern : {PATTERN}");
    Console.WriteLine("Reçoit : parking.alertes.co2 + parking.alertes.places");
    Console.WriteLine("Ne reçoit PAS : parking.places.* ni parking.systeme.*\n");

    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        var rk = ea.RoutingKey;
        var evt = JsonSerializer.Deserialize<EvenementParking>(
            Encoding.UTF8.GetString(ea.Body.ToArray()),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var estCritique = evt?.Type?.StartsWith("Alerte") == true;
        var icone = estCritique ? "⚠️ " : "ℹ️ ";
        Console.WriteLine($"  {icone} [ALERTES] [{rk}] {evt?.Message}");
        await channel.BasicAckAsync(ea.DeliveryTag, false);
    };
    await channel.BasicConsumeAsync(QUEUE, autoAck: false, consumer: consumer);
}
else if (choix == "6")
{
    // ── Consommateur Topic Historique (parking.#) ──────────────────
    const string EXCHANGE = "parking.events.topic";
    const string QUEUE = "historique.topic.queue";
    const string PATTERN = "parking.#";

    await channel.ExchangeDeclareAsync(EXCHANGE, ExchangeType.Topic, durable: true);
    await channel.QueueDeclareAsync(QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    await channel.QueueBindAsync(QUEUE, EXCHANGE, PATTERN);

    Console.WriteLine($"[📜 Historique] Abonné au pattern : {PATTERN} (reçoit TOUT)");
    Console.WriteLine("Reçoit : parking.places.* + parking.alertes.* + parking.systeme.*\n");

    int total = 0;
    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        total++;
        var rk = ea.RoutingKey;
        var evt = JsonSerializer.Deserialize<EvenementParking>(
            Encoding.UTF8.GetString(ea.Body.ToArray()),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Console.WriteLine($"  [{total:D4}] [HISTORIQUE] [{rk,-30}] " +
            $"{evt?.Type,-20} {evt?.Timestamp:HH:mm:ss}");
        await channel.BasicAckAsync(ea.DeliveryTag, false);
    };
    await channel.BasicConsumeAsync(QUEUE, autoAck: false, consumer: consumer);
}
else
{
    // ── Consommateur simple (choix 1 par défaut) ───────────────────
    const string QUEUE = "parking.evenements";

    await channel.QueueDeclareAsync(queue: QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

    Console.WriteLine($"[✅] En attente de messages sur '{QUEUE}'... (Ctrl+C pour arrêter)");
    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        var payload = Encoding.UTF8.GetString(ea.Body.ToArray());
        try
        {
            var evt = JsonSerializer.Deserialize<EvenementParking>(payload,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var icone = evt?.Type == "PlaceOccupee" ? "🔴" : "🟢";
            Console.WriteLine($"{icone} [{evt?.Timestamp:HH:mm:ss}] {evt?.Type} | Place {evt?.PlaceId} | {evt?.Message}");
            await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[❌] Erreur : {ex.Message}");
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
        }
    };
    await channel.BasicConsumeAsync(queue: QUEUE, autoAck: false, consumer: consumer);
}

await Task.Delay(-1);