using UnityEngine;

/// <summary>Vaschetta o bottiglia: aggiunge un ingrediente alla piadina in mano.</summary>
public class DistributoreIngrediente : Postazione
{
    [Header("Ingrediente")]
    [SerializeField] private Ingrediente ingrediente;

    public Ingrediente Ingrediente => ingrediente;

    protected override string Azione(Interazione giocatore)
    {
        Kebab kebab = giocatore.KebabInMano;
        return kebab != null && kebab.PuoAggiungere(ingrediente) ? "Aggiungi " + ingrediente.nome : null;
    }

    protected override void Esegui(Interazione giocatore) => giocatore.KebabInMano.Aggiungi(ingrediente);
}
