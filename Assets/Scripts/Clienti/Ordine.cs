using System;
using System.Collections.Generic;

/// <summary>Giudizio del cliente su ciò che ha ricevuto.</summary>
public struct Valutazione
{
    public float punteggio; // da 0 a 1
    public bool rifiutato;
    public int pagamento;   // centesimi
    public int mancia;      // centesimi
}

/// <summary>
/// Cosa ha chiesto un cliente: un piatto unico (kebab o pizza) e magari patatine e bibita.
/// Contiene le regole di prezzo e di valutazione. I prezzi sono quelli del momento dell'ordine.
/// </summary>
public class Ordine
{
    private const int PrezzoIngrediente = 50; // Ogni porzione in più nel kebab, in centesimi

    // Quanto pesa ogni errore sul punteggio
    private const float PenaMancante = 0.25f;
    private const float PenaDiTroppo = 0.15f;
    private const float PenaSenzaCarne = 0.3f; // In aggiunta a PenaMancante
    private const float PenaCruda = 0.6f;
    private const float PenaBruciata = 0.4f;

    private const float SogliaRifiuto = 0.5f;
    private const float SogliaPrezzoPieno = 0.84f;
    private const float SogliaMancia = 0.94f;
    private const float ManciaMassima = 0.2f;
    private const float VotoRinuncia = 0.4f; // Per ciò che era finito

    private readonly List<Ingrediente> richiesti;
    private readonly List<Piatto> piatti;
    private readonly List<Piatto> daRicevere;
    private readonly Dictionary<Piatto, int> prezzi = new Dictionary<Piatto, int>();

    private float sommaVoti;
    private int incassato;

    /// <summary>Ingredienti del kebab, vuoto se non ne ha chiesto uno.</summary>
    public IReadOnlyList<Ingrediente> Richiesti => richiesti;
    public IReadOnlyList<Piatto> Piatti => piatti;
    public IReadOnlyList<Piatto> DaRicevere => daRicevere;
    public bool Completo => daRicevere.Count == 0;
    public int Prezzo { get; }

    public Ordine(IEnumerable<Piatto> scelti, IEnumerable<Ingrediente> ingredienti, Func<Piatto, int> listino)
    {
        piatti = new List<Piatto>(scelti);
        daRicevere = new List<Piatto>(piatti);
        richiesti = new List<Ingrediente>(ingredienti);
        foreach (Piatto p in piatti)
        {
            prezzi[p] = listino(p) + (p.EKebab ? PrezzoIngrediente * Math.Max(0, richiesti.Count - 1) : 0);
            Prezzo += prezzi[p];
        }
    }

    public bool Aspetta(Piatto p) => daRicevere.Contains(p);

    /// <summary>Il kebab ancora da ricevere, oppure null.</summary>
    public Piatto KebabAtteso => daRicevere.Find(p => p.EKebab);

    /// <summary>Confronta il kebab con quello ordinato.</summary>
    public Valutazione Valuta(IReadOnlyList<Ingrediente> ricevuti, float cotturaCarne)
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

        punteggio = Math.Max(0f, punteggio);
        return new Valutazione { punteggio = punteggio, rifiutato = punteggio < SogliaRifiuto };
    }

    /// <summary>Segna un piatto come consegnato.</summary>
    public void Registra(Piatto p, float voto)
    {
        if (!daRicevere.Remove(p)) return;
        sommaVoti += voto * prezzi[p];
        incassato += Arrotonda(voto >= SogliaPrezzoPieno ? prezzi[p] : prezzi[p] * voto);
    }

    /// <summary>Il piatto è finito: il cliente ne fa a meno, non lo paga e ci resta un po' male.</summary>
    public void Rinuncia(Piatto p)
    {
        if (daRicevere.Remove(p)) sommaVoti += VotoRinuncia * prezzi[p];
    }

    /// <summary>Giudizio su tutto l'ordine. pazienza va da 0 (finita) a 1 (piena).</summary>
    public Valutazione Totale(float pazienza)
    {
        Valutazione v = new Valutazione { punteggio = Prezzo > 0 ? sommaVoti / Prezzo : 0f, pagamento = incassato };
        if (v.punteggio >= SogliaMancia) v.mancia = Arrotonda(incassato * ManciaMassima * pazienza);
        return v;
    }

    // Ai 10 centesimi più vicini
    private static int Arrotonda(float centesimi) => (int)Math.Round(centesimi / 10f) * 10;
}
