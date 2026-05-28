using ServiceQualite.Models;

namespace ServiceQualite.Services;

public class QualiteRepository : IQualiteRepository
{
    private readonly object _lock = new();
    private readonly List<DonneesQualite> _historique = new();
    private DonneesQualite? _derniere;

    public DonneesQualite? GetDerniereMesure() { lock (_lock) return _derniere; }

    public IEnumerable<DonneesQualite> GetHistorique()
    {
        lock (_lock) return _historique.TakeLast(50).ToList();
    }

    public void AjouterMesure(DonneesQualite mesure)
    {
        lock (_lock)
        {
            _derniere = mesure;
            _historique.Add(mesure);
        }
    }
}