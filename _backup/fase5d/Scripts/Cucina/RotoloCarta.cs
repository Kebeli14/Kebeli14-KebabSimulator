/// <summary>Incarta la piadina in mano: da quel momento non si può più modificare.</summary>
public class RotoloCarta : Postazione
{
    protected override string Azione(Interazione giocatore)
    {
        Kebab kebab = giocatore.KebabInMano;
        return kebab != null && !kebab.Incartato && !kebab.Vuoto ? "Incarta il kebab" : null;
    }

    protected override void Esegui(Interazione giocatore) => giocatore.KebabInMano.Incarta();
}
