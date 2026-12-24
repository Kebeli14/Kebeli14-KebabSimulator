using System.Collections.Generic;

/// <summary>Giudizio del cliente sul kebab ricevuto.</summary>
public struct Valutazione
{
    public float punteggio; // da 0 a 1
    public bool rifiutato;
    public int pagamento;   // centesimi
    public int mancia;      // centesimi
}

/// <summary>Cosa ha chiesto un cliente. Contiene le regole di prezzo e di valutazione.</summary>
public class Ordine
{
    // Prezzi in centesimi
    private const int PrezzoBase = 450;       // Piadina e una porzione di carne
    private const int PrezzoIngrediente = 50; // Ogni porzione in più

    // Quanto pesa ogni errore sul punteggio
    private const float PenaMancante = 0.25f;
    private const float PenaDiTroppo = 0.15f;
    private const float PenaSenzaCarne = 0.3f; // In aggiunta a PenaMancante
    private const float PenaCruda = 0.6f;
    private const float PenaBruciata = 0.4f;

    private const float SogliaRifiuto = 0.5f;
    private const float SogliaPrezzoPieno = 0.84f;
    private const float SogliaMancia = 0.95f;
    private const float ManciaMassima = 0.2f;

    private readonly List<Ingrediente> richiesti;

    public IReadOnlyList<Ingrediente> Richiesti => richiesti;
    public int Prezzo => PrezzoBase + PrezzoIngrediente * System.Math.Max(0, richiesti.Count - 1);

    public Ordine(IEnumerable<Ingrediente> ingredienti) => richiesti = new List<Ingrediente>(ingredienti);

    /// <summary>Confronta il kebab con l'ordine. pazienza va da 0 (finita) a 1 (piena).</summary>
    public Valutazione Valuta(IReadOnlyList<Ingrediente> ricevuti, float cotturaCarne, float pazienza)
    {
        // Toglie dalla lista ogni ingrediente trovato: ciò che avanza è di troppo
        List<Ingrediente> avanzati = new List<Ingrediente>(ricevuti);
        float punteggio = 1f;
        bool vuoleCarne = false;
        bool haCarne = false;

        foreach (Ingrediente i in ricevuti) haCarne |= i.usaCottura;
        foreach (Ingrediente i in richiesti)
        {
            vuoleCarne |= i.usaCottura;
            if (!avanzati.Remove(i)) punteggio -= PenaMancante;
        }

        punteggio -= avanzati.Count * PenaDiTroppo;

        if (vuoleCarne && !haCarne) punteggio -= PenaSenzaCarne;
        if (haCarne && Cottura.ECruda(cotturaCarne)) punteggio -= PenaCruda;
        if (haCarne && Cottura.EBruciata(cotturaCarne)) punteggio -= PenaBruciata;

        Valutazione v = new Valutazione { punteggio = System.Math.Max(0f, punteggio) };
        v.rifiutato = v.punteggio < SogliaRifiuto;
        if (v.rifiutato) return v;

        v.pagamento = Arrotonda(v.punteggio >= SogliaPrezzoPieno ? Prezzo : Prezzo * v.punteggio);
        if (v.punteggio >= SogliaMancia) v.mancia = Arrotonda(Prezzo * ManciaMassima * pazienza);
        return v;
    }

    // Ai 10 centesimi più vicini
    private static int Arrotonda(float centesimi) => (int)System.Math.Round(centesimi / 10f) * 10;
}
