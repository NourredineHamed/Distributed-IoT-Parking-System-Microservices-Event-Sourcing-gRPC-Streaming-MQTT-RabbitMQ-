using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ParkingConsole.Models;
using ParkingConsole.Services;
using ParkingApi.Configuration;
using ParkingApi.Models;

namespace ParkingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlaceController : ControllerBase
{
    private readonly IPlaceService _placeService;
    private readonly ILogger<PlaceController> _logger;
    private readonly ParkingSettings _settings;

    public PlaceController(
        IPlaceService placeService,
        ILogger<PlaceController> logger,
        IOptions<ParkingSettings> settings)
    {
        _placeService = placeService;
        _logger = logger;
        _settings = settings.Value;
    }

    // ── GET /api/place ──────────────────────────────────────────
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<Place>>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<List<Place>>> GetAllPlaces()
    {
        _logger.LogInformation("GET /api/place - Début récupération des places");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        List<Place> places = _placeService.Obtenir();
        stopwatch.Stop();
        _logger.LogInformation("GET /api/place - {Count} places récupérées en {Ms}ms",
            places.Count, stopwatch.ElapsedMilliseconds);
        return Ok(ApiResponse<List<Place>>.SuccessResponse(places, "Places récupérées avec succès"));
    }

    // ── GET /api/place/libres ───────────────────────────────────
    [HttpGet("libres")]
    [ProducesResponseType(typeof(ApiResponse<List<Place>>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<List<Place>>> GetPlacesLibres()
    {
        _logger.LogInformation("GET /api/place/libres");
        List<Place> placesLibres = _placeService.ObteniePlacesLibres();
        return Ok(ApiResponse<List<Place>>.SuccessResponse(placesLibres, "Places libres récupérées"));
    }

    // ── GET /api/place/resume ───────────────────────────────────
    [HttpGet("resume")]
    [ProducesResponseType(typeof(ApiResponse<ResumeParkingDto>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<ResumeParkingDto>> GetResume()
    {
        _logger.LogInformation("GET /api/place/resume");
        ResumeParkingDto resume = _placeService.ObteniRresume();
        return Ok(ApiResponse<ResumeParkingDto>.SuccessResponse(resume, "Résumé récupéré"));
    }

    // ── GET /api/place/config ───────────────────────────────────
    [HttpGet("config")]
    [ProducesResponseType(typeof(ApiResponse<ParkingSettings>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<ParkingSettings>> GetConfiguration()
    {
        _logger.LogInformation("GET /api/place/config");
        return Ok(ApiResponse<ParkingSettings>.SuccessResponse(_settings, "Configuration récupérée"));
    }

    // ── GET /api/place/stats ────────────────────────────────────
    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<object>> GetStats()
    {
        _logger.LogInformation("GET /api/place/stats");
        var places = _placeService.Obtenir();
        var stats = new
        {
            totalPlaces = places.Count,
            parEtage = places.GroupBy(p => p.Etage).Select(g => new
            {
                etage = g.Key,
                total = g.Count(),
                occupees = g.Count(p => p.EstOccupee),
                libres = g.Count(p => !p.EstOccupee),
                tauxOccupation = Math.Round((double)g.Count(p => p.EstOccupee) / g.Count() * 100, 1)
            }).OrderBy(e => e.etage),
            resume = _placeService.ObteniRresume()
        };
        return Ok(ApiResponse<object>.SuccessResponse(stats, "Statistiques récupérées"));
    }

    // ── GET /api/place/etage/{etage} ────────────────────────────
    [HttpGet("etage/{etage}")]
    [ProducesResponseType(typeof(ApiResponse<List<Place>>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<List<Place>>> GetPlacesByEtage(int etage)
    {
        _logger.LogInformation("GET /api/place/etage/{Etage}", etage);
        List<Place> places = _placeService.ObtenirParEtage(etage);
        return Ok(ApiResponse<List<Place>>.SuccessResponse(places, $"Places de l'étage {etage}"));
    }

    // ── GET /api/place/test-error ───────────────────────────────
    [HttpGet("test-error")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public ActionResult TestError()
    {
        _logger.LogInformation("GET /api/place/test-error - Exception volontaire");
        throw new InvalidOperationException("Ceci est une exception de test !");
    }

    // ── GET /api/place/{id} ─────────────────────────────────────
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status404NotFound)]
    public ActionResult<ApiResponse<Place>> GetPlaceById(int id)
    {
        _logger.LogDebug("GET /api/place/{Id}", id);
        Place? place = _placeService.Obtenir(id);
        if (place == null)
        {
            _logger.LogWarning("GET /api/place/{Id} - Place non trouvée", id);
            return NotFound(ApiResponse<Place>.ErrorResponse(
                $"La place avec l'ID {id} n'existe pas.",
                new List<string> { "PLACE_NOT_FOUND" }));
        }
        _logger.LogInformation("GET /api/place/{Id} - Place n°{Numero} trouvée", id, place.Numero);
        return Ok(ApiResponse<Place>.SuccessResponse(place));
    }

    // ── PUT /api/place/{id} ─────────────────────────────────────
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status400BadRequest)]
    public ActionResult<ApiResponse<Place>> UpdatePlace(int id, [FromBody] UpdatePlaceRequest request)
    {
        using (_logger.BeginScope("UpdatePlace - PlaceId: {PlaceId}", id))
        {
            _logger.LogInformation("PUT /api/place/{Id} - EstOccupee: {EstOccupee}", id, request.EstOccupee);

            Place? place = _placeService.Obtenir(id);
            if (place == null)
            {
                _logger.LogWarning("PUT /api/place/{Id} - Place non trouvée", id);
                return NotFound(ApiResponse<Place>.ErrorResponse($"La place avec l'ID {id} n'existe pas."));
            }

            if (place.EstOccupee == request.EstOccupee)
            {
                _logger.LogWarning("PUT /api/place/{Id} - Aucun changement (déjà {Etat})", id,
                    request.EstOccupee ? "occupée" : "libre");
                return BadRequest(ApiResponse<Place>.ErrorResponse(
                    $"La place est déjà {(request.EstOccupee ? "occupée" : "libre")}."));
            }

            bool success = request.EstOccupee
                ? _placeService.OccuperPlace(id)
                : _placeService.LibererPlace(id);

            if (request.EstOccupee)
            {
                var resume = _placeService.ObteniRresume();
                if (resume.TauxOccupation >= _settings.SeuilAlerteOccupation)
                {
                    _logger.LogWarning("⚠️ ALERTE : Taux d'occupation à {Taux}% (seuil: {Seuil}%)",
                        resume.TauxOccupation, _settings.SeuilAlerteOccupation);
                }
            }

            if (!success)
            {
                _logger.LogError("PUT /api/place/{Id} - Échec de la mise à jour", id);
                return BadRequest(ApiResponse<Place>.ErrorResponse("Impossible de mettre à jour la place."));
            }

            place = _placeService.Obtenir(id);
            _logger.LogInformation("PUT /api/place/{Id} - Mise à jour réussie", id);
            return Ok(ApiResponse<Place>.SuccessResponse(place!, "Place mise à jour avec succès"));
        }
    }

    // ── POST /api/place ─────────────────────────────────────────
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public ActionResult<ApiResponse<Place>> CreatePlace([FromBody] CreatePlaceRequest request)
    {
        _logger.LogInformation("POST /api/place - Création place n°{Numero}", request.Numero);

        var places = _placeService.Obtenir();
        if (places.Any(p => p.Numero == request.Numero && p.Etage == request.Etage))
        {
            _logger.LogWarning("Place n°{Numero} étage {Etage} existe déjà", request.Numero, request.Etage);
            return BadRequest(ApiResponse<Place>.ErrorResponse(
                $"Une place n°{request.Numero} existe déjà à l'étage {request.Etage}.",
                new List<string> { "Numéro de place en doublon" }));
        }

        int newId = places.Count > 0 ? places.Max(p => p.Id) + 1 : 1;
        Place newPlace = new Place(newId, request.Numero, request.Etage, request.Description);

        _logger.LogInformation("Place n°{Numero} créée (ID: {Id})", newPlace.Numero, newPlace.Id);
        return CreatedAtAction(nameof(GetPlaceById), new { id = newPlace.Id },
            ApiResponse<Place>.SuccessResponse(newPlace, "Place créée avec succès"));
    }

    // ── DELETE /api/place/{id} ──────────────────────────────────
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<Place>), StatusCodes.Status404NotFound)]
    public ActionResult DeletePlace(int id)
    {
        _logger.LogInformation("DELETE /api/place/{Id}", id);
        Place? place = _placeService.Obtenir(id);
        if (place == null)
        {
            _logger.LogWarning("DELETE /api/place/{Id} - Place non trouvée", id);
            return NotFound(ApiResponse<Place>.ErrorResponse($"La place avec l'ID {id} n'existe pas."));
        }
        _logger.LogInformation("DELETE /api/place/{Id} - Suppression réussie", id);
        return NoContent();
    }
}