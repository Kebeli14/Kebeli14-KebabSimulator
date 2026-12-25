using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Forno elettrico o a legna. Quello elettrico si ferma da solo quando è cotto; quello a legna è più
/// veloce e più buono, ma consuma un ceppo per infornata e se ti distrai brucia tutto.
/// </summary>
public class Forno : MonoBehaviour, IInteragibile, IInformazione, ISalvabile, IUsaIdArredo, IRifornibile
{
    [SerializeField] private string id;

    [Tooltip("Dove si appoggiano le pietanze.")]
    [SerializeField] private Transform[] posti;

    [Tooltip("2 = cuoce in metà tempo.")]
    [SerializeField, Min(0.1f)] private float velocita = 1f;

    [Header("Solo forno a legna")]
    [Tooltip("Vuoto per il forno elettrico.")]
    [SerializeField] private Prodotto legna;
    [SerializeField, Min(1)] private int capacitaLegna = 40;
    [SerializeField] private GameObject[] ceppiVisibili;
    [SerializeField] private GameObject fuoco;
    [SerializeField] private Light bagliore;

    private static readonly List<Forno> tutti = new List<Forno>();

    private Pietanza[] dentro;
    private int ceppi;
    private float luceNormale;
    private readonly StringBuilder testo = new StringBuilder();

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutti.Clear();

    public static IReadOnlyList<Forno> Tutti => tutti;

    public bool ALegna => legna != null;
    public Prodotto Prodotto => legna;
    public int Quantita => ceppi;
    public bool ScortaBassa => ALegna && ceppi <= capacitaLegna / 5;

    /// <summary>Vero se si può infornare adesso.</summary>
    public bool Libero => PostoLibero() >= 0 && (!ALegna || ceppi > 0);

    private void Awake()
    {
        dentro = new Pietanza[posti.Length];
        if (bagliore != null) luceNormale = bagliore.intensity;
        AggiornaLegna();
    }

    private void OnEnable()
    {
        tutti.Add(this);
        GestoreSalvataggio.Registra(this);
        Magazzino.Registra(this);
    }

    private void OnDisable()
    {
        tutti.Remove(this);
        GestoreSalvataggio.Rimuovi(this);
        Magazzino.Rimuovi(this);
    }

    public void ImpostaId(string nuovoId) => id = nuovoId;

    private void Update()
    {
        if (bagliore != null && ceppi > 0) bagliore.intensity = luceNormale * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 5f, 0f));

        foreach (Pietanza p in dentro)
        {
            if (p == null) continue;
            float prima = p.Livello;
            float ritmo = prima < Cottura.Ideale ? velocita : velocita * 0.5f; // Bruciare richiede più tempo: c'è margine per arrivare
            p.Cuoci(Time.deltaTime * ritmo / p.Piatto.secondiCottura, ALegna ? Cottura.Massima : Cottura.Ideale);
            if (prima < Cottura.Ideale && p.Livello >= Cottura.Ideale) GestoreSuoni.Riproduci(Suono.Campanello, transform.position, 1.7f, 0.6f); // Ding!
        }
    }

    // ---------- Infornare e sfornare ----------

    private int PostoLibero() => System.Array.FindIndex(dentro, p => p == null);

    /// <summary>La pietanza di quel tipo più vicina alla cottura giusta, oppure null.</summary>
    public Pietanza Cerca(Piatto piatto)
    {
        Pietanza scelta = null;
        foreach (Pietanza p in dentro)
        {
            if (p == null || p.Piatto != piatto || p.Bruciata) continue;
            if (scelta == null || p.Livello > scelta.Livello) scelta = p;
        }
        return scelta;
    }

    public Pietanza PrimaBruciata() => System.Array.Find(dentro, p => p != null && p.Bruciata);

    public void Inforna(Pietanza p)
    {
        int posto = PostoLibero();
        if (posto < 0) return;
        if (ALegna)
        {
            ceppi--;
            AggiornaLegna();
        }
        p.ALegna = ALegna;
        Metti(p, posto);
        GestoreSuoni.Riproduci(Suono.PiazzaMobile, transform.position, 1.3f, 0.5f);
    }

    private void Metti(Pietanza p, int posto)
    {
        dentro[posto] = p;
        p.Oggetto.CediA(posti[posto], Vector3.up * (p.MezzaMisura.y + 0.002f), Quaternion.identity); // I posti sono sul piano di cottura
    }

    /// <summary>La toglie dal forno: chi la chiama deve subito prenderla in mano.</summary>
    public void Sforna(Pietanza p)
    {
        int posto = System.Array.IndexOf(dentro, p);
        if (posto >= 0) dentro[posto] = null;
        GestoreSuoni.Riproduci(Suono.Posa, transform.position);
    }

    // ---------- Legna ----------

    public bool PuoRicevere(Scatola s) => ALegna && !s.Vuota && s.Prodotto == legna && ceppi < capacitaLegna;

    public void Rifornisci(Scatola s)
    {
        ceppi += s.Preleva(capacitaLegna - ceppi);
        AggiornaLegna();
        GestoreSuoni.Riproduci(Suono.Riempi, transform.position);
    }

    private void AggiornaLegna()
    {
        if (!ALegna) return;
        fuoco.SetActive(ceppi > 0);
        int visibili = Mathf.CeilToInt((float)ceppi / capacitaLegna * ceppiVisibili.Length);
        for (int i = 0; i < ceppiVisibili.Length; i++) ceppiVisibili[i].SetActive(i < visibili);
    }

    // ---------- Interazione ----------

    public string Informazione
    {
        get
        {
            testo.Clear();
            if (ALegna) testo.Append(ceppi > 0 ? "Legna: " + ceppi + "/" + capacitaLegna : "Legna finita: ordinala al computer");
            foreach (Pietanza p in dentro)
            {
                if (p == null) continue;
                if (testo.Length > 0) testo.Append('\n');
                testo.Append(p.Piatto.nome).Append(": ").Append(Cottura.Descrivi(p.Livello));
                if (p.Livello < Cottura.Ideale) testo.Append(' ').Append(Mathf.FloorToInt(p.Livello * 100f)).Append('%');
            }
            return testo.Length > 0 ? testo.ToString() : "Forno vuoto";
        }
    }

    public string Suggerimento(Interazione giocatore)
    {
        if (giocatore.ScatolaInMano != null) return PuoRicevere(giocatore.ScatolaInMano) ? "Metti la legna" : null;

        if (giocatore.HaOggettoInMano)
        {
            Pietanza mia = InMano(giocatore);
            return mia != null && mia.Piatto.InForno && !mia.Bruciata && Libero ? "Inforna " + mia.Piatto.nome.ToLower() : null;
        }

        Pietanza pronta = PiuCotta();
        return pronta != null ? "Sforna " + pronta.Piatto.nome.ToLower() + " (" + Cottura.Descrivi(pronta.Livello) + ")" : null;
    }

    public void Interagisci(Interazione giocatore)
    {
        if (giocatore.ScatolaInMano != null)
        {
            Rifornisci(giocatore.ScatolaInMano);
            return;
        }
        if (giocatore.HaOggettoInMano)
        {
            Inforna(InMano(giocatore));
            return;
        }

        Pietanza p = PiuCotta();
        Sforna(p);
        p.Oggetto.TornaLibero(p.transform.position, Quaternion.identity);
        giocatore.Prendi(p.Oggetto);
    }

    private static Pietanza InMano(Interazione giocatore) => giocatore.OggettoInMano.GetComponent<Pietanza>();

    private Pietanza PiuCotta()
    {
        Pietanza scelta = null;
        foreach (Pietanza p in dentro)
        {
            if (p != null && (scelta == null || p.Livello > scelta.Livello)) scelta = p;
        }
        return scelta;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        DatiForno mio = new DatiForno { id = id, legna = ceppi };
        foreach (Pietanza p in dentro)
        {
            if (p != null) mio.dentro.Add(new DatiInForno { piatto = p.Piatto.codice, cottura = p.Livello });
        }
        dati.forni.Add(mio);
    }

    public void Carica(DatiSalvataggio dati)
    {
        for (int i = 0; i < dentro.Length; i++)
        {
            if (dentro[i] != null) Destroy(dentro[i].gameObject);
            dentro[i] = null;
        }

        DatiForno mio = dati.forni.Find(f => f.id == id);
        if (mio == null) return;

        ceppi = ALegna ? Mathf.Clamp(mio.legna, 0, capacitaLegna) : 0;
        AggiornaLegna();
        foreach (DatiInForno d in mio.dentro)
        {
            Piatto piatto = GestoreSalvataggio.Catalogo != null ? GestoreSalvataggio.Catalogo.TrovaPiatto(d.piatto) : null;
            int posto = PostoLibero();
            if (piatto == null || piatto.prefab == null || posto < 0) continue;

            OggettoRaccoglibile nuovo = Instantiate(piatto.prefab);
            nuovo.name = piatto.prefab.name;
            Pietanza p = nuovo.GetComponent<Pietanza>();
            p.Imposta(d.cottura, ALegna);
            Metti(p, posto);
        }
    }
}
