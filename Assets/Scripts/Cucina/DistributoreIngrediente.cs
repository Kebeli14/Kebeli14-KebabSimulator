using UnityEngine;

/// <summary>Vaschetta o bottiglia: aggiunge un ingrediente alla piadina in mano.</summary>
public class DistributoreIngrediente : Postazione
{
    [Header("Ingrediente")]
    [SerializeField] private Ingrediente ingrediente;

    public Ingrediente Ingrediente => ingrediente;

    protected override string Azione(Interazione giocatore)
    {
        Kebab kebab = Destinazione(giocatore);
        return kebab != null && kebab.PuoAggiungere(ingrediente) ? "Aggiungi " + ingrediente.nome : null;
    }

    protected override void Esegui(Interazione giocatore) => MettiSu(Destinazione(giocatore));

    /// <summary>Con le mani vuote condisce la piadina appoggiata lì vicino.</summary>
    private Kebab Destinazione(Interazione giocatore)
    {
        return giocatore.HaOggettoInMano ? giocatore.KebabInMano : Kebab.Appoggiato(transform.position);
    }

    /// <summary>Lancia una manciata sulla piadina. La scorta la scala chi chiama.</summary>
    public void MettiSu(Kebab kebab)
    {
        PezziInVolo.Lancia(ingrediente, null, transform.position + Vector3.up * 0.05f, kebab.transform.position + Vector3.up * 0.02f, 7);
        kebab.Aggiungi(ingrediente);
    }
}
