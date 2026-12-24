using UnityEngine;

/// <summary>Elimina l'oggetto che il giocatore ha in mano.</summary>
public class Cestino : MonoBehaviour, IInteragibile
{
    public string Suggerimento(Interazione giocatore)
    {
        return giocatore.HaOggettoInMano ? "Butta " + giocatore.OggettoInMano.Nome : null;
    }

    public void Interagisci(Interazione giocatore) => giocatore.OggettoInMano.Elimina();
}
