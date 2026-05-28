using System.Net.Http.Json;
using System.Text.Json;

var gateway = "http://localhost:5000";

// ✅ HttpClient qui suit les redirections automatiquement
var handler = new HttpClientHandler
{
    AllowAutoRedirect = true,
    ServerCertificateCustomValidationCallback =
        HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
};
var http = new HttpClient(handler) { BaseAddress = new Uri(gateway) };

Console.WriteLine("=====================================================");
Console.WriteLine("  Client Parking Intelligent - Simulation Application");
Console.WriteLine("=====================================================");
Console.WriteLine();

// ── ETAPE 1 : Authentification ─────────────────────────────────────
Console.WriteLine("[1] Authentification aupres de la Gateway...");

try
{
    var loginPayload = new { username = "operateur", password = "oper456" };
    var loginResponse = await http.PostAsJsonAsync("/auth/login", loginPayload);

    if (!loginResponse.IsSuccessStatusCode)
    {
        Console.WriteLine($"  ECHEC : {loginResponse.StatusCode}");
        Console.WriteLine("  Appuyez sur une touche pour quitter...");
        Console.ReadKey();
        return;
    }

    var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
    var token = loginData.GetProperty("token").GetString()!;
    var role = loginData.GetProperty("role").GetString()!;
    var user = loginData.GetProperty("user").GetString()!;

    Console.WriteLine($"  OK - Connecte en tant que : {user} (role: {role})");
    Console.WriteLine($"  Token expire dans : {loginData.GetProperty("expiresIn")} secondes");
    Console.WriteLine();

    http.DefaultRequestHeaders.Authorization =
        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

    // ── ETAPE 2 : Etat des places ──────────────────────────────────
    Console.WriteLine("[2] Consultation des places disponibles...");
    try
    {
        var placesResponse = await http.GetFromJsonAsync<JsonElement>("/api/places");
        var places = placesResponse.EnumerateArray().ToList();
        var libres = places.Count(p => !p.GetProperty("estOccupee").GetBoolean());
        var total = places.Count;

        Console.WriteLine($"  Total : {total} places | Libres : {libres} | Occupees : {total - libres}");

        foreach (var place in places.Take(5))
        {
            var etat = place.GetProperty("estOccupee").GetBoolean() ? "OCCUPEE" : "LIBRE  ";
            var numero = place.GetProperty("numero").GetString();
            var etage = place.GetProperty("etage").GetInt32();
            Console.WriteLine($"  [{etat}] Place {numero} - Etage {etage}");
        }
        if (places.Count > 5)
            Console.WriteLine($"  ... et {places.Count - 5} autres places");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  Erreur places : {ex.Message}");
    }
    Console.WriteLine();

    // ── ETAPE 3 : Statistiques ─────────────────────────────────────
    Console.WriteLine("[3] Statistiques d'occupation...");
    try
    {
        var stats = await http.GetFromJsonAsync<JsonElement>("/api/places/stats");
        Console.WriteLine($"  Taux d'occupation : {stats.GetProperty("tauxOccupation")}%");
        Console.WriteLine($"  Places libres     : {stats.GetProperty("libres")}");
        Console.WriteLine($"  Places occupees   : {stats.GetProperty("occupees")}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  Statistiques non disponibles : {ex.Message}");
    }
    Console.WriteLine();

    // ── ETAPE 4 : Qualite de l'air ─────────────────────────────────
    Console.WriteLine("[4] Qualite de l'air...");
    try
    {
        var qualite = await http.GetFromJsonAsync<JsonElement>("/api/qualite");
        Console.WriteLine($"  CO2         : {qualite.GetProperty("co2Ppm")} ppm");
        Console.WriteLine($"  Niveau      : {qualite.GetProperty("niveau")}");
        Console.WriteLine($"  Temperature : {qualite.GetProperty("temperature")} C");
    }
    catch
    {
        Console.WriteLine("  Service Qualite non disponible (normal si CapteurSimule pas lance)");
    }
    Console.WriteLine();

    // ── ETAPE 5 : Alertes ─────────────────────────────────────────
    Console.WriteLine("[5] Alertes recentes...");
    try
    {
        var alertes = await http.GetFromJsonAsync<JsonElement>("/api/notif");
        var liste = alertes.EnumerateArray().ToList();
        if (liste.Count == 0)
            Console.WriteLine("  Aucune alerte en cours");
        else
            foreach (var a in liste.Take(3))
                Console.WriteLine($"  ALERTE : {a.GetProperty("type")} - " +
                    $"{a.GetProperty("tauxOccupation")}% a {a.GetProperty("timestamp")}");
    }
    catch
    {
        Console.WriteLine("  Service Notifications non disponible");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"  Erreur generale : {ex.Message}");
}

Console.WriteLine();
Console.WriteLine("=====================================================");
Console.WriteLine("  Consultation terminee avec succes !");
Console.WriteLine("=====================================================");
Console.WriteLine();
Console.WriteLine("Appuyez sur une touche pour quitter...");
Console.ReadKey();   // ✅ Empêche la fermeture automatique