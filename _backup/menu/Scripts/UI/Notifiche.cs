using System;
using UnityEngine;

/// <summary>
/// Messaggi brevi per il giocatore. Chiunque può chiamare Notifiche.Mostra("...")
/// senza conoscere l'interfaccia che li disegna.
/// </summary>
public static class Notifiche
{
    public static event Action<string> NuovoMessaggio;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => NuovoMessaggio = null;

    public static void Mostra(string testo) => NuovoMessaggio?.Invoke(testo);

    /// <summary>Come Mostra, ma con il suono di errore: qualcosa non si può fare.</summary>
    public static void MostraErrore(string testo)
    {
        GestoreSuoni.Riproduci(Suono.Errore);
        Mostra(testo);
    }
}
