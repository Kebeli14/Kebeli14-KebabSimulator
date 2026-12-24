using UnityEngine;

/// <summary>Vaschetta o bottiglia: aggiunge un ingrediente alla piadina in mano.</summary>
public class DistributoreIngrediente : MonoBehaviour, IInteragibile
{
    [SerializeField] private Ingrediente ingrediente;

    public string Suggerimento(Interazione giocatore)
    {
        Kebab kebab = giocatore.KebabInMano;
        return kebab != null && kebab.PuoAggiungere(ingrediente) ? "Aggiungi " + ingrediente.nome : null;
    }

    public void Interagisci(Interazione giocatore) => giocatore.KebabInMano.Aggiungi(ingrediente);
}
