using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menu e prezzi del locale. Prezzi alti rendono di più, ma tengono lontana la gente e la
/// scontentano. Con più stelle i clienti accettano di pagare di più.
/// </summary>
[RequireComponent(typeof(Reputazione))]
public class Listino : MonoBehaviour, ISalvabile
{
    private class Voce
    {
        public int prezzo;
        public bool attivo = true;
    }

    public const int Passo = 10; // centesimi

    [SerializeField] private Catalogo catalogo;

    [Tooltip("Quanto si può superare il prezzo giusto per ogni stella, senza che i clienti si lamentino.")]
    [SerializeField, Range(0f, 0.3f)] private float tolleranzaPerStella = 0.08f;

    private readonly Dictionary<Piatto, Voce> voci = new Dictionary<Piatto, Voce>();
    private Reputazione reputazione;

    public IReadOnlyList<Piatto> Piatti => catalogo.piatti;

    private void Awake()
    {
        reputazione = GetComponent<Reputazione>();
        foreach (Piatto p in catalogo.piatti) voci[p] = new Voce { prezzo = p.prezzoConsigliato };
    }

    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    // ---------- Prezzi ----------

    public int Prezzo(Piatto p) => voci[p].prezzo;
    public bool Attivo(Piatto p) => voci[p].attivo;
    public void Attiva(Piatto p, bool attivo) => voci[p].attivo = attivo;

    /// <summary>Dalla metà al triplo del prezzo giusto.</summary>
    public void Cambia(Piatto p, int centesimi)
    {
        voci[p].prezzo = Mathf.Clamp(voci[p].prezzo + centesimi, p.prezzoConsigliato / 2, p.prezzoConsigliato * 3);
    }

    /// <summary>1 = prezzo giusto, 2 = il doppio.</summary>
    public float Rapporto(Piatto p) => (float)voci[p].prezzo / p.prezzoConsigliato;

    private float Tolleranza => 1f + tolleranzaPerStella * reputazione.Stelle;

    public string Giudizio(Piatto p)
    {
        float r = Rapporto(p);
        if (r < 0.9f) return "conveniente";
        if (r <= Tolleranza) return "giusto";
        return r <= Tolleranza * 1.25f ? "caro" : "troppo caro";
    }

    /// <summary>Media dei piatti in vendita: quelli unici contano il doppio.</summary>
    private float RapportoMedio
    {
        get
        {
            float somma = 0f, peso = 0f;
            foreach (Piatto p in catalogo.piatti)
            {
                if (!InVendita(p)) continue;
                float quanto = p.principale ? 2f : 1f;
                somma += Rapporto(p) * quanto;
                peso += quanto;
            }
            return peso > 0f ? somma / peso : 1f;
        }
    }

    /// <summary>Sopra 1 i clienti arrivano più di rado.</summary>
    public float MoltiplicatoreAttesa
    {
        get
        {
            float r = RapportoMedio;
            if (r > 1f) r = Mathf.Max(1f, r / Mathf.Lerp(1f, Tolleranza, 0.5f)); // Un po' sopra il giusto nessuno ci fa caso
            return Mathf.Clamp(Mathf.Pow(r, 1.7f), 0.7f, 3.5f);
        }
    }

    /// <summary>Quanto toglie alla recensione un listino troppo caro, da 0 a 0,35.</summary>
    public float Scontento => Mathf.Clamp((RapportoMedio - Tolleranza) * 0.7f, 0f, 0.35f);

    // ---------- Disponibilità ----------

    public bool InVendita(Piatto p) => Attivo(p) && Mancanza(p) == null;

    /// <summary>Perché non si può vendere, oppure null se è tutto pronto.</summary>
    public string Mancanza(Piatto p)
    {
        if (p.EKebab) return null;
        if (Magazzino.Trova<DistributorePietanza>(d => d.Piatto == p) == null) return "Serve: " + p.mobile;
        if (p.InForno)
        {
            if (Forno.Tutti.Count == 0) return "Serve un forno";
            bool funziona = false;
            foreach (Forno f in Forno.Tutti) funziona |= !f.ALegna || f.Quantita > 0;
            if (!funziona) return "Manca la legna";
        }
        return Magazzino.QuantitaDi(p.prodotto) > 0 ? null : "Scorte finite";
    }

    /// <summary>Vero se di quel piatto non c'è più nulla: né scorte, né pezzi pronti o in forno.</summary>
    public bool Esaurito(Piatto p)
    {
        if (p.EKebab || Magazzino.QuantitaDi(p.prodotto) > 0) return false;
        foreach (Pietanza x in Pietanza.Tutte) if (x.Piatto == p && !x.Bruciata && !x.Consegnata) return false;
        return true;
    }

    // ---------- Ordini ----------

    /// <summary>Un ordine casuale tra ciò che si può preparare adesso.</summary>
    public Ordine NuovoOrdine(IEnumerable<Ingrediente> ingredientiKebab)
    {
        Piatto unico = null;
        float totale = 0f;
        foreach (Piatto p in catalogo.piatti)
        {
            if (!p.principale || !InVendita(p)) continue;
            float peso = p.richiesta / Mathf.Max(0.3f, Rapporto(p));
            totale += peso;
            if (Random.value * totale < peso) unico = p;
        }
        if (unico == null) unico = catalogo.TrovaPiatto(Piatto.CodiceKebab); // Qualcosa da mangiare c'è sempre

        List<Piatto> piatti = new List<Piatto> { unico };
        foreach (Piatto p in catalogo.piatti)
        {
            if (p.principale || !InVendita(p)) continue;
            if (Random.value < p.richiesta / Mathf.Pow(Rapporto(p), 1.5f)) piatti.Add(p);
        }
        return new Ordine(piatti, unico.EKebab ? ingredientiKebab : new Ingrediente[0], Prezzo);
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        foreach (KeyValuePair<Piatto, Voce> v in voci)
        {
            dati.listino.Add(new DatiPrezzo { piatto = v.Key.codice, prezzo = v.Value.prezzo, spento = !v.Value.attivo });
        }
    }

    public void Carica(DatiSalvataggio dati)
    {
        foreach (KeyValuePair<Piatto, Voce> v in voci)
        {
            DatiPrezzo d = dati.listino.Find(x => x.piatto == v.Key.codice);
            v.Value.prezzo = d != null ? d.prezzo : v.Key.prezzoConsigliato;
            v.Value.attivo = d == null || !d.spento;
        }
    }
}
