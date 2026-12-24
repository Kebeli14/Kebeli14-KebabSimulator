using UnityEngine;

/// <summary>Elimina l'oggetto che il giocatore ha in mano.</summary>
public class Cestino : MonoBehaviour, IInteragibile
{
    public string Suggerimento(Interazione giocatore)
    {
        if (!giocatore.HaOggettoInMano) return null;

        // Una scatola ancora piena è merce pagata: non si butta per sbaglio
        if (giocatore.ScatolaInMano != null && !giocatore.ScatolaInMano.Vuota) return null;

        return "Butta " + giocatore.OggettoInMano.Nome;
    }

    public void Interagisci(Interazione giocatore)
    {
        giocatore.OggettoInMano.Elimina();
        GestoreSuoni.Riproduci(Suono.Cestino, transform.position);
    }
}
