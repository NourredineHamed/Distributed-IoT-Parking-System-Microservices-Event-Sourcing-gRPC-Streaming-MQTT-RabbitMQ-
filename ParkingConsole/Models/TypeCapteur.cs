using System;
using System.Collections.Generic;
using System.Text;

namespace ParkingConsole.Models;

public enum TypeCapteur
{
    Presence,    // Détecte si une voiture est parquée
    CO2,         // Mesure le niveau de CO₂
    Temperature, // Mesure la température
    Humidite,    // Mesure l'humidité
    Lumiere      // Mesure le niveau de lumière
}