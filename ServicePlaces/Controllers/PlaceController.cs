using Microsoft.AspNetCore.Mvc;
using ServicePlaces.Services;

namespace ServicePlaces.Controllers;

[ApiController]
[Route("api/places")]
public class PlaceController : ControllerBase
{
    private readonly IPlaceRepository _repository;
    private readonly ILogger<PlaceController> _logger;

    public PlaceController(
        IPlaceRepository repository,
        ILogger<PlaceController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>Retourne toutes les places avec leur état actuel.</summary>
    [HttpGet]
    public IActionResult GetAll()
    {
        _logger.LogInformation("[REST] GET /api/places");
        return Ok(_repository.GetAll());
    }

    /// <summary>Retourne une place par son ID.</summary>
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var place = _repository.GetById(id);
        if (place is null)
        {
            _logger.LogWarning("[REST] Place {Id} non trouvée", id);
            return NotFound(new { message = $"Place {id} introuvable" });
        }
        return Ok(place);
    }

    /// <summary>Retourne uniquement les places libres.</summary>
    [HttpGet("libres")]
    public IActionResult GetLibres()
    {
        var libres = _repository.GetLibres();
        _logger.LogInformation("[REST] {Count} places libres", libres.Count());
        return Ok(libres);
    }

    /// <summary>Endpoint de santé du microservice.</summary>
    [HttpGet("/api/health")]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "UP",
            service = "Service Places",
            timestamp = DateTime.UtcNow
        });
    }
    // Ajouter dans PlaceController.cs
    [HttpGet("stats")]
    public IActionResult GetStats()
    {
        var toutes = _repository.GetAll().ToList();
        var occupees = toutes.Count(p => p.EstOccupee);
        var libres = toutes.Count - occupees;
        var taux = toutes.Count > 0
            ? Math.Round((double)occupees / toutes.Count * 100, 1)
            : 0;

        return Ok(new
        {
            Total = toutes.Count,
            Occupees = occupees,
            Libres = libres,
            TauxOccupation = taux
        });
    }
}