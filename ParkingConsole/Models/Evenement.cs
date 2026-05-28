using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Models;

public class Evenement
{
    public int Id { get; set; }
    public TypeEvenement Type { get; set; }
    public DateTime Timestamp { get; set; }
    public string Donnees { get; set; }
    public int? PlaceId { get; set; }
    public int? CapteurId { get; set; }

    public Evenement(int id, TypeEvenement type, string donnees,
                     int? placeId = null, int? capteurId = null)
    {
        Id = id;
        Type = type;
        Timestamp = DateTime.Now;
        Donnees = donnees;
        PlaceId = placeId;
        CapteurId = capteurId;
    }

    public string Afficher()
    {
        string date = Timestamp.ToString("dd/MM/yyyy HH:mm:ss");
        string place = PlaceId.HasValue ? $"Place {PlaceId}" : "---";
        string capteur = CapteurId.HasValue ? $"Capteur {CapteurId}" : "---";
        return $"[{date}] {Type,-20} | Place : {place,-10} | Capteur : {capteur,-12} | {Donnees}";
    }

    public override string ToString()
    {
        return $"E{Id}({Type})";
    }
}
