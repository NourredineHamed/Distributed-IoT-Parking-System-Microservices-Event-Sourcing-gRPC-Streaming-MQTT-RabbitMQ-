namespace CapteurSimule.Models;

public class PlaceEtat
{
    public string PlaceId { get; set; } = string.Empty;
    public string Etat { get; set; } = "libre";
    public int NiveauBatterie { get; set; }
    public int Rssi { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}