namespace ServiceHistorique.Projections;

public record EtatPlace(
    int PlaceId,
    bool EstOccupee,
    DateTime DerniereModification,
    int NombreOccupations,
    int NombreLiberations
);

public interface IPlaceProjection
{
    IReadOnlyList<EtatPlace> ProjecterTout();
    EtatPlace? ProjecterPlace(int placeId, DateTime? jusqu_au = null);
}