/// <summary>
/// Giardino accanto al locale. All'inizio è chiuso e incolto: si compra dal cancello con E
/// o dal computer, poi si arreda come il locale e i clienti ci possono mangiare. Con l'acquisto si apre anche una porta dal locale.
/// </summary>
public class Giardino : Espansione, IInteragibile
{
    public override string Nome => "Giardino";
    public override string Descrizione => "Spazio all'aperto accanto al locale";

    public string Suggerimento(Interazione giocatore) => Comprata ? null : "Compra il giardino (" + Euro.Formatta(Prezzo) + ")";
    public void Interagisci(Interazione giocatore) => Compra();

    protected override void ScriviStato(DatiSalvataggio dati, bool comprata) => dati.giardino = comprata;
    protected override bool LeggiStato(DatiSalvataggio dati) => dati.giardino;
}
