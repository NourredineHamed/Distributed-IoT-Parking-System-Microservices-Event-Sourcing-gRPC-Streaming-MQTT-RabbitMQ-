using CapteurSimule.Services;

Console.Title = "CapteurSimule — Parking IoT";
Console.WriteLine("======================================");
Console.WriteLine(" Simulateur de Capteurs IoT — TP14  ");
Console.WriteLine("======================================");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    Console.WriteLine("\n[INFO] Arrêt demandé...");
    e.Cancel = true;
    cts.Cancel();
};

var service = new CapteurService();
try
{
    await service.ConnecterAsync(cts.Token);
    await service.DemarrerPublicationAsync(cts.Token);  // CO2 géré à l'intérieur
}
catch (OperationCanceledException)
{
    Console.WriteLine("[INFO] Simulation terminée.");
}
finally
{
    await service.ArretAsync();
    Console.WriteLine("[INFO] Déconnecté du broker. Au revoir !");
}