using System;
using System.Collections.Generic;
using System.Text;
namespace ParkingConsole.ListeChainee;

public class Noeud<T>
{
    public T Donnee { get; set; }
    public Noeud<T>? Suivant { get; set; }

    public Noeud(T donnee)
    {
        Donnee = donnee;
        Suivant = null;
    }
}