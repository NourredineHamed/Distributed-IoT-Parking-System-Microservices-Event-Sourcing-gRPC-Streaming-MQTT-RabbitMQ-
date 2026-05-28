using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using ParkingRabbitMQ.Models;

Console.WriteLine("Choisissez le mode :");
Console.WriteLine("  1 - Producteur simple (queue directe)");
Console.WriteLine("  2 - Producteur Fanout (exchange)");
Console.WriteLine("  3 - Producteur Direct (routing key)");
Console.WriteLine("  4 - Producteur Topic  (wildcards) ← NOUVEAU");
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

var random = new Random();
int compteur = 0;

if (choix == "2")
{
    // ── Producteur Fanout ──────────────────────────────────────────
    const string EXCHANGE = "parking.events.fanout";

    await channel.ExchangeDeclareAsync(exchange: EXCHANGE,
        type: ExchangeType.Fanout, durable: true, autoDelete: false);
    Console.WriteLine($"[✅] Exchange Fanout '{EXCHANGE}' — publication toutes les 2s (Ctrl+C pour arrêter)");

    while (true)
    {
        var placeId = random.Next(1, 6);
        var evt = new EvenementParking
        {
            Type = random.NextDouble() > 0.3 ? "PlaceOccupee" : "PlaceLibree",
            PlaceId = placeId,
            Message = $"Place {placeId} → {(random.NextDouble() > 0.3 ? "OCCUPÉE" : "LIBRE")}"
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        await channel.BasicPublishAsync(exchange: EXCHANGE, routingKey: "",
            mandatory: false,
            basicProperties: new BasicProperties { Persistent = true },
            body: body);

        Console.WriteLine($"[{++compteur:D4}] Fanout → {evt.Type} | Place {placeId}");
        await Task.Delay(2000);
    }
}
else if (choix == "3")
{
    // ── Producteur Direct ──────────────────────────────────────────
    const string EXCHANGE = "parking.events.direct";
    const string RK_PLACE_OCCUPEE = "place.occupee";
    const string RK_PLACE_LIBREE = "place.libree";
    const string RK_ALERTE = "alerte";

    await channel.ExchangeDeclareAsync(exchange: EXCHANGE,
        type: ExchangeType.Direct, durable: true, autoDelete: false);
    Console.WriteLine($"[✅] Exchange Direct '{EXCHANGE}' — publication toutes les 1.5s (Ctrl+C pour arrêter)");

    while (true)
    {
        var tirage = random.NextDouble();
        EvenementParking evt;
        string routingKey;

        if (tirage < 0.1)
        {
            evt = new EvenementParking { Type = "Alerte", PlaceId = 0, Message = "Parking >80%" };
            routingKey = RK_ALERTE;
        }
        else if (tirage < 0.55)
        {
            int p = random.Next(1, 6);
            evt = new EvenementParking { Type = "PlaceOccupee", PlaceId = p, Message = $"Place {p} OCCUPÉE" };
            routingKey = RK_PLACE_OCCUPEE;
        }
        else
        {
            int p = random.Next(1, 6);
            evt = new EvenementParking { Type = "PlaceLibree", PlaceId = p, Message = $"Place {p} LIBRE" };
            routingKey = RK_PLACE_LIBREE;
        }

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        await channel.BasicPublishAsync(exchange: EXCHANGE, routingKey: routingKey,
            mandatory: false,
            basicProperties: new BasicProperties { Persistent = true },
            body: body);

        Console.WriteLine($"[{++compteur:D4}] Direct [{routingKey,-15}] → {evt.Message}");
        await Task.Delay(1500);
    }
}
else if (choix == "4")
{
    // ── Producteur Topic ───────────────────────────────────────────
    const string EXCHANGE = "parking.events.topic";
    const string RK_PLACE_OCCUPEE = "parking.places.occupee";
    const string RK_PLACE_LIBREE = "parking.places.libree";
    const string RK_ALERTE_CO2 = "parking.alertes.co2";
    const string RK_ALERTE_PLACES = "parking.alertes.places";
    const string RK_SYSTEME_BOOT = "parking.systeme.demarrage";

    await channel.ExchangeDeclareAsync(exchange: EXCHANGE,
        type: ExchangeType.Topic, durable: true, autoDelete: false);
    Console.WriteLine($"[✅] Exchange Topic '{EXCHANGE}' déclaré\n");

    // Événement de démarrage
    var evtBoot = new EvenementParking
    {
        Type = "SystemeDemarrage",
        Message = "Service Places démarré"
    };
    var bodyBoot = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evtBoot));
    await channel.BasicPublishAsync(exchange: EXCHANGE, routingKey: RK_SYSTEME_BOOT,
        mandatory: false,
        basicProperties: new BasicProperties { Persistent = true },
        body: bodyBoot);
    Console.WriteLine($"[0000] {RK_SYSTEME_BOOT,-28} → {evtBoot.Message}");

    Console.WriteLine("\nPublication continue... (Ctrl+C pour arrêter)\n");

    var placeIds = new[] { 1, 2, 3, 4, 5 };

    while (true)
    {
        compteur++;
        var placeId = placeIds[random.Next(placeIds.Length)];
        var estOccupee = random.NextDouble() > 0.4;

        // 1. Événement place
        var rkPlace = estOccupee ? RK_PLACE_OCCUPEE : RK_PLACE_LIBREE;
        var evtPlace = new EvenementParking
        {
            Type = estOccupee ? "PlaceOccupee" : "PlaceLibree",
            PlaceId = placeId,
            Message = $"Place {placeId} → {(estOccupee ? "OCCUPÉE" : "LIBRE")}"
        };
        var bodyPlace = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evtPlace));
        await channel.BasicPublishAsync(exchange: EXCHANGE, routingKey: rkPlace,
            mandatory: false,
            basicProperties: new BasicProperties { Persistent = true },
            body: bodyPlace);
        Console.WriteLine($"[{compteur:D4}] {rkPlace,-28} → {evtPlace.Message}");

        // 2. Alerte CO2 tous les 8 messages
        if (compteur % 8 == 0)
        {
            var co2 = random.Next(400, 1200);
            var evtCo2 = new EvenementParking
            {
                Type = co2 > 800 ? "AlerteCO2" : "CO2Normal",
                Message = $"CO2 mesuré : {co2} ppm{(co2 > 800 ? " ⚠️" : "")}"
            };
            var bodyCo2 = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evtCo2));
            await channel.BasicPublishAsync(exchange: EXCHANGE, routingKey: RK_ALERTE_CO2,
                mandatory: false,
                basicProperties: new BasicProperties { Persistent = true },
                body: bodyCo2);
            Console.WriteLine($"[{compteur:D4}] {RK_ALERTE_CO2,-28} → {evtCo2.Message}");
        }

        // 3. Alerte taux occupation tous les 15 messages
        if (compteur % 15 == 0)
        {
            var occupees = random.Next(0, 6);
            var taux = (occupees * 100) / 5;
            var evtOccup = new EvenementParking
            {
                Type = taux >= 80 ? "AlerteOccupation" : "OccupationNormale",
                Message = $"Taux occupation : {taux}% ({occupees}/5 places)"
            };
            var bodyOccup = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evtOccup));
            await channel.BasicPublishAsync(exchange: EXCHANGE, routingKey: RK_ALERTE_PLACES,
                mandatory: false,
                basicProperties: new BasicProperties { Persistent = true },
                body: bodyOccup);
            Console.WriteLine($"[{compteur:D4}] {RK_ALERTE_PLACES,-28} → {evtOccup.Message}");
        }

        await Task.Delay(1500);
    }
}
else
{
    // ── Producteur simple choix 1 par défaut ───────────────────────
    const string QUEUE = "parking.evenements";

    await channel.QueueDeclareAsync(queue: QUEUE, durable: true,
        exclusive: false, autoDelete: false, arguments: null);
    Console.WriteLine("[✅] Connecté — Publication toutes les 2s (Ctrl+C pour arrêter)");

    while (true)
    {
        var placeId = random.Next(1, 6);
        var estOccupee = random.NextDouble() > 0.4;
        var evt = new EvenementParking
        {
            Type = estOccupee ? "PlaceOccupee" : "PlaceLibree",
            PlaceId = placeId,
            Message = $"Place {placeId} est maintenant {(estOccupee ? "OCCUPÉE" : "LIBRE")}"
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        var props = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(exchange: "", routingKey: QUEUE,
            mandatory: false, basicProperties: props, body: body);

        Console.WriteLine($"[{++compteur:D4}] Publié → {evt.Type} | Place {placeId}");
        await Task.Delay(2000);
    }
}