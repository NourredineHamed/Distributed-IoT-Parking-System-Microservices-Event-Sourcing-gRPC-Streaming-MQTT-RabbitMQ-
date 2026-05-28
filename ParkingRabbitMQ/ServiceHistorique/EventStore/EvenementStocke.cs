namespace ServiceHistorique.EventStore;

public sealed class EvenementStocke
{
    public long SequenceId { get; init; }
    public string RoutingKey { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public int PlaceId { get; init; }
    public DateTime Timestamp { get; init; }
    public string? Message { get; init; }
    public DateTime DateIngestion { get; init; } = DateTime.UtcNow;
}