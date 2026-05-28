using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Repositories;

using ParkingConsole.Models;

public interface IPlaceRepository
{
    List<Place> Obtenir();
    Place? Obtenir(int id);
    void Ajouter(Place place);
    bool MettreAJour(Place place);
    bool Supprimer(int id);
    int Compter();
    int CompterLibres();
    int CompterOccupees();
}