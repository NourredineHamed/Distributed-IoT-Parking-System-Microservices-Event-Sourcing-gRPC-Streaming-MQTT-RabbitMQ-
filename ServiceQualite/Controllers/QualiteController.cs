using Microsoft.AspNetCore.Mvc;
using ServiceQualite.Services;

namespace ServiceQualite.Controllers;

[ApiController]
[Route("api/qualite")]
public class QualiteController : ControllerBase
{
    private readonly IQualiteRepository _repo;

    public QualiteController(IQualiteRepository repo) => _repo = repo;

    [HttpGet]
    public IActionResult Get()
    {
        var mesure = _repo.GetDerniereMesure();
        return mesure is null
            ? NotFound(new { message = "Aucune mesure disponible" })
            : Ok(mesure);
    }

    [HttpGet("historique")]
    public IActionResult GetHistorique() => Ok(_repo.GetHistorique());
}