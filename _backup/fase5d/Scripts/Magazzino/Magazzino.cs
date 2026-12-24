using System.Collections.Generic;
using UnityEngine;

/// <summary>Chi contiene merce: postazioni, girarrosto e scatole.</summary>
public interface IScorta
{
    Prodotto Prodotto { get; }
    int Quantita { get; }
}

/// <summary>Sa quanta merce c'è in tutto il locale, scatole comprese.</summary>
public static class Magazzino
{
    private static readonly List<IScorta> scorte = new List<IScorta>();

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => scorte.Clear();

    public static void Registra(IScorta s)
    {
        if (!scorte.Contains(s)) scorte.Add(s);
    }

    public static void Rimuovi(IScorta s) => scorte.Remove(s);

    public static int QuantitaDi(Prodotto prodotto)
    {
        int totale = 0;
        foreach (IScorta s in scorte)
        {
            if (s.Prodotto == prodotto) totale += s.Quantita;
        }
        return totale;
    }
}
