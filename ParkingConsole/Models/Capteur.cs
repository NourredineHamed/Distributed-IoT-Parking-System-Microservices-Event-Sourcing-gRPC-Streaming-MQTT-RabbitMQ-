using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Models;

public class Capteur
{
    public int Id { get; set; }
    public TypeCapteur Type { get; set; }
    public int PlaceId { get; set; }
    public bool EstActif { get; set; }
    public double DerniereValeur { get; set; }
    public DateTime DateDerniereMesure { get; set; }

    public Capteur(int id, TypeCapteur type, int placeId)
    {
        Id = id;
        Type = type;
        PlaceId = placeId;
        EstActif = true;
        DerniereValeur = 0;
        DateDerniereMesure = DateTime.Now;
    }

    public void MettreAJourValeur(double valeur)
    {
        DerniereValeur = valeur;
        DateDerniereMesure = DateTime.Now;
    }

    public void Activer()
    {
        EstActif = true;
    }

    public void Desactiver()
    {
        EstActif = false;
    }

    public string Afficher()
    {
        string etat = EstActif ? "ACTIF  " : "INACTIF";
        string date = DateDerniereMesure.ToString("dd/MM/yyyy HH:mm:ss");
        string placeInfo = PlaceId == -1 ? "Global" : $"Place {PlaceId}";
        return $"Capteur n°{Id} | {Type,-12} | {placeInfo,-10} | {etat} | Valeur : {DerniereValeur,6:F1} | Mesure : {date}";
    }

    public override string ToString()
    {
        return $"C{Id}({Type})";
    }
}
