using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Services;

using ParkingConsole.Models;

public interface IPlaceService
{
    List<Place> Obtenir();
    Place? Obtenir(int id);
    bool OccuperPlace(int placeId);
    bool LibererPlace(int placeId);
    ResumeParkingDto ObteniRresume();
    List<Place> ObteniePlacesLibres();
    List<Place> ObtenirParEtage(int etage);
}