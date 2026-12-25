using UnityEngine;

/// <summary>Elimina l'oggetto che il giocatore ha in mano.</summary>
public class Cestino : MonoBehaviour, IInteragibile
{
    public string Suggerimento(Interazione giocatore)
    {
        if (!giocatore.HaOggettoInMano) return null;

        // Una scatola ancora piena è merce pagata: non si butta per sbaglio
        if (giocatore.ScatolaInMano != null && !giocatore.ScatolaInMano.Vuota) return null;

        // Gli attrezzi servono sempre
        if (giocatore.OggettoInMano.TryGetComponent(out AttrezzoPulizia _)) return null;

        // Il piatto di metallo resta: si butta solo la carne
        if (giocatore.OggettoInMano.TryGetComponent(out PiattoCarne piatto)) return piatto.Porzioni > 0 ? "Butta la carne del piatto" : null;

        return "Butta " + giocatore.OggettoInMano.Nome;
    }

    public void Interagisci(Interazione giocatore)
    {
        if (giocatore.OggettoInMano.TryGetComponent(out PiattoCarne piatto))
        {
            piatto.Svuota();
            GestoreSuoni.Riproduci(Suono.Cestino, transform.position);
            return;
        }

        bool rifiuto = giocatore.OggettoInMano.ERifiuto;
        giocatore.OggettoInMano.Elimina();
        GestoreSuoni.Riproduci(rifiuto ? Suono.Sacco : Suono.Cestino, transform.position);
    }
}
