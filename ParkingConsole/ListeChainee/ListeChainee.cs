using System;
using System.Collections.Generic;
using System.Net;
using System.Runtime.ConstrainedExecution;
using System.Text;

namespace ParkingConsole.ListeChainee;

public class ListeChainee<T>
{
    private Noeud<T>? _tete;
    private int _taille;

    public ListeChainee()
    {
        _tete = null;
        _taille = 0;
    }

    public int Taille => _taille;

    public void Ajouter(T donnee)
    {
        Noeud<T> nouveauNoeud = new Noeud<T>(donnee);
        if (_tete == null)
        {
            _tete = nouveauNoeud;
        }
        else
        {
            Noeud<T> courant = _tete;
            while (courant.Suivant != null)
            {
                courant = courant.Suivant;
            }
            courant.Suivant = nouveauNoeud;
        }
        _taille++;
    }

    public void AjouterAuDebut(T donnee)
    {
        Noeud<T> nouveauNoeud = new Noeud<T>(donnee);
        nouveauNoeud.Suivant = _tete;
        _tete = nouveauNoeud;
        _taille++;
    }

    public T? Obtenir(int index)
    {
        if (index < 0 || index >= _taille)
        {
            Console.WriteLine($" ⚠️ Index {index} hors limites (taille : {_taille})");
            return default;
        }
        Noeud<T> courant = _tete!;
        for (int i = 0; i < index; i++)
        {
            courant = courant.Suivant!;
        }
        return courant.Donnee;
    }

    public bool Supprimer(int index)
    {
        if (index < 0 || index >= _taille || _tete == null)
            return false;

        if (index == 0)
        {
            _tete = _tete.Suivant;
        }
        else
        {
            Noeud<T> courant = _tete;
            for (int i = 0; i < index - 1; i++)
            {
                courant = courant.Suivant!;
            }
            courant.Suivant = courant.Suivant?.Suivant;
        }
        _taille--;
        return true;
    }

    public bool EstVide()
    {
        return _tete == null;
    }

    public void AfficherTout()
    {
        if (_tete == null)
        {
            Console.WriteLine(" (Liste vide)");
            return;
        }
        Noeud<T> courant = _tete;
        int index = 0;
        while (courant != null)
        {
            Console.WriteLine($" [{index}] {courant.Donnee}");
            courant = courant.Suivant!;
            index++;
        }
    }

    public void AfficherStructure()
    {
        if (_tete == null)
        {
            Console.WriteLine(" (Liste vide)");
            return;
        }
        Noeud<T> courant = _tete;
        while (courant != null)
        {
            if (courant.Suivant != null)
                Console.Write($"[{courant.Donnee}] ──► ");
            else
                Console.Write($"[{courant.Donnee}] ──► null");
            courant = courant.Suivant!;
        }
        Console.WriteLine();
    }
}

