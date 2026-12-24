using UnityEngine;

/// <summary>Incarta la piadina in mano: da quel momento non si può più modificare.</summary>
public class RotoloCarta : MonoBehaviour, IInteragibile
{
    public string Suggerimento(Interazione giocatore)
    {
        Kebab kebab = giocatore.KebabInMano;
        return kebab != null && !kebab.Incartato && !kebab.Vuoto ? "Incarta il kebab" : null;
    }

    public void Interagisci(Interazione giocatore) => giocatore.KebabInMano.Incarta();
}
