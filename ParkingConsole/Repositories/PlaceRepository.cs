using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Repositories;

using ParkingConsole.Models;

public class PlaceRepository : IPlaceRepository
{
    private readonly List<Place> _places;

    public PlaceRepository()
    {
        _places = new List<Place>
        {
            new Place(1, 101, 1, "Côté entrée"),
            new Place(2, 102, 1, "Côté sortie"),
            new Place(3, 103, 1, ""),
            new Place(4, 104, 1, "Côté fenêtre"),
            new Place(5, 201, 2, "Côté ascenseur"),
            new Place(6, 202, 2, ""),
            new Place(7, 203, 2, "Réservée handicap"),
            new Place(8, 204, 2, "Côté escalier"),
            new Place(9, 301, 3, ""),
            new Place(10, 302, 3, "Côté terrasse"),
            new Place(11, 303, 3, ""),
            new Place(12, 304, 3, "Côté fenêtre"),
        };
    }

    public List<Place> Obtenir() => _places;

    public Place? Obtenir(int id)
    {
        foreach (Place place in _places)
            if (place.Id == id) return place;
        return null;
    }

    public void Ajouter(Place place) => _places.Add(place);

    public bool MettreAJour(Place place)
    {
        for (int i = 0; i < _places.Count; i++)
        {
            if (_places[i].Id == place.Id)
            {
                _places[i] = place;
                return true;
            }
        }
        return false;
    }

    public bool Supprimer(int id)
    {
        for (int i = 0; i < _places.Count; i++)
        {
            if (_places[i].Id == id)
            {
                _places.RemoveAt(i);
                return true;
            }
        }
        return false;
    }

    public int Compter() => _places.Count;

    public int CompterLibres()
    {
        int count = 0;
        foreach (Place place in _places)
            if (!place.EstOccupee) count++;
        return count;
    }

    public int CompterOccupees()
    {
        int count = 0;
        foreach (Place place in _places)
            if (place.EstOccupee) count++;
        return count;
    }
}