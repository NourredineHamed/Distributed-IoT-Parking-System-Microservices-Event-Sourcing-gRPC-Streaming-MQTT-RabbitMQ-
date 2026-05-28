using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Models;

public class ResumeParkingDto
{
    public int TotalPlaces { get; set; }
    public int PlacesLibres { get; set; }
    public int PlacesOccupees { get; set; }
    public double TauxOccupation { get; set; }
    public bool EstPlein { get; set; }
    public bool EstVide { get; set; }
}
