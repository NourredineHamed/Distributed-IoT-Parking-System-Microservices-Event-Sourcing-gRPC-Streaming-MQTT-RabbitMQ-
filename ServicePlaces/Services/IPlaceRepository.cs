using ServicePlaces.Models;

namespace ServicePlaces.Services;

public interface IPlaceRepository
{
    IEnumerable<Place> GetAll();
    Place? GetById(int id);
    void UpdateEtat(int placeId, bool estOccupee, DateTime timestamp); // ← int
    IEnumerable<Place> GetLibres();
}