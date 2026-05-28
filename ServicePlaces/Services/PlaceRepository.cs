using ServicePlaces.Models;

namespace ServicePlaces.Services;

public class PlaceRepository : IPlaceRepository
{
    private readonly AlerteRabbitMqService _alerteService;
    private readonly ILogger<PlaceRepository> _logger;
    private readonly object _lock = new();

    private readonly List<Place> _places = new()
    {
        new Place { Id = 1,  Numero = "A01", Etage = 0, EstOccupee = false },
        new Place { Id = 2,  Numero = "A02", Etage = 0, EstOccupee = false },
        new Place { Id = 3,  Numero = "A03", Etage = 0, EstOccupee = false },
        new Place { Id = 4,  Numero = "A04", Etage = 0, EstOccupee = false },
        new Place { Id = 5,  Numero = "A05", Etage = 0, EstOccupee = false },
        new Place { Id = 6,  Numero = "A06", Etage = 0, EstOccupee = false },
        new Place { Id = 7,  Numero = "A07", Etage = 0, EstOccupee = false },
        new Place { Id = 8,  Numero = "A08", Etage = 0, EstOccupee = false },
        new Place { Id = 9,  Numero = "A09", Etage = 0, EstOccupee = false },
        new Place { Id = 10, Numero = "A10", Etage = 0, EstOccupee = false },
    };

    private const double SeuilAlerte = 0.80;
    private bool _alerteEnvoyee = false;

    public PlaceRepository(
        AlerteRabbitMqService alerteService,
        ILogger<PlaceRepository> logger)
    {
        _alerteService = alerteService;
        _logger = logger;
    }

    public IEnumerable<Place> GetAll()
    {
        lock (_lock) return _places.ToList();
    }

    public Place? GetById(int id)
    {
        lock (_lock) return _places.FirstOrDefault(p => p.Id == id);
    }

    public IEnumerable<Place> GetLibres()
    {
        lock (_lock) return _places.Where(p => !p.EstOccupee).ToList();
    }

    public void UpdateEtat(int placeId, bool estOccupee, DateTime timestamp)
    {
        lock (_lock)
        {
            var place = _places.FirstOrDefault(p => p.Id == placeId);
            if (place is not null)
            {
                place.EstOccupee = estOccupee;
                place.DerniereMiseAJour = timestamp;
            }

            var occupees = _places.Count(p => p.EstOccupee);
            var taux = (double)occupees / _places.Count;

            _logger.LogInformation(
                "[Occupation] {Occ}/{Total} = {Taux}%",
                occupees, _places.Count, Math.Round(taux * 100, 1));

            if (taux >= SeuilAlerte && !_alerteEnvoyee)
            {
                _alerteEnvoyee = true;
                var libres = _places.Count - occupees;

                _logger.LogWarning(
                    "[Alerte] Occupation critique : {Taux}% ({Libres} places libres)",
                    Math.Round(taux * 100, 1), libres);

                _alerteService.PublierAlerte(Math.Round(taux * 100, 1), libres);
            }
            else if (taux < SeuilAlerte)
            {
                _alerteEnvoyee = false;
            }
        }
    }
}