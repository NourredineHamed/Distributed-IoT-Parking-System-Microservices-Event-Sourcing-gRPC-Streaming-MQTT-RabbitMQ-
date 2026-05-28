using ServiceHistorique.Models;

namespace ServiceHistorique.EventStore;

public interface IEventStore
{
    void Append(string routingKey, EvenementParking evt);
    IReadOnlyList<EvenementStocke> GetAll();
    IReadOnlyList<EvenementStocke> GetByPlaceId(int placeId);
    IReadOnlyList<EvenementStocke> GetByType(string type);
    long Count { get; }
}