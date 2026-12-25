/// <summary>Incarta la piadina in mano: da quel momento non si può più modificare.</summary>
public class RotoloCarta : Postazione
{
    protected override string Azione(Interazione giocatore)
    {
        Kebab kebab = DaIncartare(giocatore);
        return kebab != null && !kebab.Incartato && !kebab.Vuoto ? "Incarta il kebab" : null;
    }

    protected override void Esegui(Interazione giocatore) => DaIncartare(giocatore).Incarta();

    private Kebab DaIncartare(Interazione giocatore)
    {
        return giocatore.HaOggettoInMano ? giocatore.KebabInMano : Kebab.Appoggiato(transform.position);
    }
}
