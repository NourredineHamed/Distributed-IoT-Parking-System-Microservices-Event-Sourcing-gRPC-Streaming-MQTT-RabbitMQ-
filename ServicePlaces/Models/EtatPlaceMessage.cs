namespace ServicePlaces.Models;

public class EtatPlaceMessage
{
    public int PlaceId { get; set; }        // ✅ int, pas string
    public bool EstOccupee { get; set; }    // ✅ bool
    public DateTime Timestamp { get; set; }
    public string CapteurId { get; set; } = string.Empty;
    public int NiveauBatterie { get; set; }
    public int Rssi { get; set; }
}