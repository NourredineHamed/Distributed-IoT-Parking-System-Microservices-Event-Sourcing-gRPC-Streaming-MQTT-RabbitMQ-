using ServiceHistorique.Models;

namespace ServiceHistorique.EventStore;

public class InMemoryEventStore : IEventStore
{
    private readonly List<EvenementStocke> _events = new();
    private readonly object _lock = new();
    private long _sequence = 0;

    public long Count
    {
        get { lock (_lock) return _events.Count; }
    }

    public void Append(string routingKey, EvenementParking evt)
    {
        lock (_lock)
        {
            _sequence++;
            _events.Add(new EvenementStocke
            {
                SequenceId = _sequence,
                RoutingKey = routingKey,
                Type = evt.Type,
                PlaceId = evt.PlaceId,
                Timestamp = evt.Timestamp,
                Message = evt.Message,
                DateIngestion = DateTime.UtcNow
            });
        }
    }

    public IReadOnlyList<EvenementStocke> GetAll()
    {
        lock (_lock) return _events.AsReadOnly();
    }

    public IReadOnlyList<EvenementStocke> GetByPlaceId(int placeId)
    {
        lock (_lock)
            return _events
                .Where(e => e.PlaceId == placeId)
                .OrderBy(e => e.SequenceId)
                .ToList()
                .AsReadOnly();
    }

    public IReadOnlyList<EvenementStocke> GetByType(string type)
    {
        lock (_lock)
            return _events
                .Where(e => e.Type.Equals(type, StringComparison.OrdinalIgnoreCase))
                .ToList()
                .AsReadOnly();
    }
}