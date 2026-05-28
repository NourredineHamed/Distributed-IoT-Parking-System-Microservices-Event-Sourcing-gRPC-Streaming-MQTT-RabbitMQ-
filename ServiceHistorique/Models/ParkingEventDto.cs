namespace ServiceHistorique.Models
{
    public class ParkingEventDto
    {
      
            public string Type { get; set; } = "";
            public int PlaceId { get; set; }
            public string Message { get; set; } = "";
            public DateTime Timestamp { get; set; }
        
    }
}
