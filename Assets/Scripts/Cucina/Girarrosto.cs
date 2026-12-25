using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Va sulla carne dello spiedo. La carne gira e cuoce solo lo strato esterno:
/// ogni strato dà alcune porzioni, poi sotto compare carne ancora cruda.
/// </summary>
public class Girarrosto : MonoBehaviour, IInteragibile, IInformazione, IRifornibile, ISalvabile, IUsaIdArredo
{
    [Header("Collegamenti")]
    [SerializeField] private Ingrediente carne;

    [Tooltip("Merce che lo rifornisce.")]
    [SerializeField] private Prodotto prodotto;
    [SerializeField] private Transform[] partiRotanti;
    [SerializeField] private string id;

    [Header("Accensione")]
    [Tooltip("Resistenze che diventano incandescenti.")]
    [SerializeField] private Renderer[] resistenze;
    [SerializeField] private Renderer spia;

    [Tooltip("Secondi per scaldarsi o raffreddarsi.")]
    [SerializeField, Min(0.1f)] private float secondiRiscaldamento = 4f;

    [Header("Rotazione e cottura")]
    [SerializeField] private float gradiAlSecondo = 40f;

    [Tooltip("Secondi perché uno strato crudo raggiunga la cottura ideale.")]
    [SerializeField, Min(1f)] private float secondiCottura = 50f;

    [Header("Quantità")]
    [SerializeField, Min(1)] private int porzioniTotali = 30;
    [SerializeField, Min(1)] private int porzioniPerStrato = 3;

    [Tooltip("Attivo per quelli comprati: arrivano senza carne.")]
    [SerializeField] private bool vuotoAllInizio;

    // Quanto resta sottile la carne quando sta per finire (1 = dimensione piena)
    private const float SpessoreMinimo = 0.35f;
    private const float CotturaSorvegliata = 1.2f;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");
    private static readonly Color resistenzaFredda = new Color(0.22f, 0.2f, 0.2f);
    private static readonly Color resistenzaCalda = new Color(1f, 0.33f, 0.07f);
    private static readonly Color spiaSpenta = new Color(0.25f, 0.06f, 0.05f);
    private static readonly Color spiaAccesa = new Color(0.3f, 1f, 0.35f);

    private static readonly List<Girarrosto> tutti = new List<Girarrosto>();

    private Renderer disegno;
    private MaterialPropertyBlock blocco;
    private Vector3 scalaPiena;

    private float cottura = 0.8f; // La giornata inizia con la carne quasi pronta
    private int porzioniRimaste;
    private int porzioniNelloStrato;
    private AudioSource sfrigolio;
    private float calore; // 0 freddo, 1 a temperatura

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutti.Clear();

    public static IReadOnlyList<Girarrosto> Tutti => tutti;

    /// <summary>Vero se almeno un girarrosto con la carne è rimasto acceso.</summary>
    public static bool QualcunoAcceso => tutti.Exists(g => g.Acceso && g.porzioniRimaste > 0);

    /// <summary>Da spento non gira e non cuoce.</summary>
    public bool Acceso { get; private set; }

    private void Awake()
    {
        disegno = GetComponent<Renderer>();
        blocco = new MaterialPropertyBlock();
        scalaPiena = transform.localScale;
        porzioniRimaste = vuotoAllInizio ? 0 : porzioniTotali;
        porzioniNelloStrato = porzioniPerStrato;
        AggiornaDimensione();
    }

    public void ImpostaId(string nuovoId) => id = nuovoId;

    public Prodotto Prodotto => prodotto;
    public int Quantita => porzioniRimaste;

    public string Informazione
    {
        get
        {
            if (porzioniRimaste == 0) return "Carne finita: ordinala al computer";
            string testo = "Carne: " + porzioniRimaste + " porzioni, " + Cottura.Descrivi(cottura) + (Acceso ? "" : " (girarrosto spento)");
            PiattoCarne piatto = PiattoCarne.InMano;
            if (piatto == null) return testo + "\nPer tagliarla serve il piatto di metallo";
            if (piatto.Pieno) return testo + "\nIl piatto è pieno";
            return testo + "\n[Click] Tieni premuto e passa la lama su e giù" + (TaglioCarne.Avanzamento > 0f ? "  " + Mathf.FloorToInt(TaglioCarne.Avanzamento * 100f) + "%" : "");
        }
    }

    /// <summary>Accende o spegne. Chiamato dall'interruttore.</summary>
    public void Commuta()
    {
        Acceso = !Acceso;
        GestoreSuoni.Riproduci(Suono.RuotaMobile, transform.position, 0.8f);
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

    private void Start() => sfrigolio = GestoreSuoni.CreaCiclo(Suono.Sfrigolio, transform);

    private void Update()
    {
        calore = Mathf.MoveTowards(calore, Acceso ? 1f : 0f, Time.deltaTime / secondiRiscaldamento);
        AggiornaSfrigolio();
        ColoraResistenze();

        foreach (Transform parte in partiRotanti)
        {
            if (parte != null) parte.Rotate(0f, gradiAlSecondo * (Acceso ? 1f : 0f) * Time.deltaTime, 0f, Space.Self);
        }

        if (porzioniRimaste == 0) return;

        float massimo = Sorvegliato ? CotturaSorvegliata : Cottura.Massima;
        cottura = Mathf.Max(cottura, Mathf.Min(cottura + calore * Time.deltaTime / secondiCottura, massimo));
        blocco.SetColor(ProprietaColore, Cottura.Colore(cottura));
        disegno.SetPropertyBlock(blocco);
    }

    /// <summary>Più la carne è cotta, più sfrigola. Senza carne sta zitto.</summary>
    private void AggiornaSfrigolio()
    {
        if (sfrigolio == null) return;
        float forza = porzioniRimaste > 0 ? calore * Mathf.Lerp(0.3f, 1f, cottura / Cottura.Massima) : 0f;
        sfrigolio.volume = forza * GestoreSuoni.VolumeDi(Suono.Sfrigolio);
    }

    private void ColoraResistenze()
    {
        blocco.SetColor(ProprietaColore, Color.Lerp(resistenzaFredda, resistenzaCalda, calore));
        if (resistenze != null)
        {
            foreach (Renderer r in resistenze) if (r != null) r.SetPropertyBlock(blocco);
        }

        if (spia == null) return;
        blocco.SetColor(ProprietaColore, Acceso ? spiaAccesa : spiaSpenta);
        spia.SetPropertyBlock(blocco);
    }

    // ---------- Interazione ----------

    public string Suggerimento(Interazione giocatore)
    {
        // Uno spiedo nuovo si monta solo quando il vecchio è finito
        Scatola scatola = giocatore.ScatolaInMano;
        if (scatola != null)
        {
            return PuoRicevere(scatola) ? "Monta il nuovo spiedo" : null;
        }

        if (porzioniRimaste == 0) return null;

        // A mani vuote si può solo buttare lo strato bruciato
        if (!giocatore.HaOggettoInMano && Cottura.EBruciata(cottura)) return "Scarta lo strato bruciato";

        return null;
    }

    public void Interagisci(Interazione giocatore)
    {
        if (giocatore.ScatolaInMano != null)
        {
            Rifornisci(giocatore.ScatolaInMano);
        }
        else
        {
            TogliPorzioni(porzioniNelloStrato);
            GestoreSuoni.Riproduci(Suono.Carne, transform.position);
        }

        AggiornaDimensione();
    }

    // ---------- Taglio e rifornimento ----------

    public bool ScortaBassa => porzioniRimaste == 0;
    public bool PuoRicevere(Scatola scatola) => porzioniRimaste == 0 && !scatola.Vuota && scatola.Prodotto == prodotto;

    public void Rifornisci(Scatola scatola)
    {
        porzioniRimaste = scatola.Preleva(porzioniTotali);
        GestoreSuoni.Riproduci(Suono.PiazzaMobile, transform.position);
        NuovoStrato();
        AggiornaDimensione();
    }

    public float CotturaAttuale => cottura;

    /// <summary>Metri di carne dall'alto in basso.</summary>
    public float AltezzaCarne => transform.lossyScale.y * 2f;

    /// <summary>Lo segna il cuoco: finché c'è lui la fiamma resta bassa e la carne non brucia.</summary>
    public bool Sorvegliato { get; set; }

    /// <summary>Toglie una porzione, per il piatto. Restituisce false se la carne è finita.</summary>
    public bool TagliaPorzione(out float quantoCotta)
    {
        quantoCotta = cottura;
        if (porzioniRimaste == 0) return false;
        TogliPorzioni(1);
        AggiornaDimensione();
        return true;
    }

    public void ScartaStrato()
    {
        TogliPorzioni(porzioniNelloStrato);
        AggiornaDimensione();
        GestoreSuoni.Riproduci(Suono.Carne, transform.position);
    }

    private void TogliPorzioni(int quante)
    {
        porzioniRimaste = Mathf.Max(0, porzioniRimaste - quante);
        porzioniNelloStrato -= quante;
        if (porzioniNelloStrato <= 0) NuovoStrato();
    }

    private void NuovoStrato()
    {
        cottura = 0f;
        porzioniNelloStrato = porzioniPerStrato;
    }

    /// <summary>La carne si assottiglia man mano che viene tagliata.</summary>
    private void AggiornaDimensione()
    {
        float spessore = Mathf.Lerp(SpessoreMinimo, 1f, (float)porzioniRimaste / porzioniTotali);
        transform.localScale = new Vector3(scalaPiena.x * spessore, scalaPiena.y, scalaPiena.z * spessore);
        disegno.enabled = porzioniRimaste > 0;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        dati.girarrosti.Add(new DatiGirarrosto
        {
            id = id,
            cottura = cottura,
            acceso = Acceso,
            porzioniRimaste = porzioniRimaste,
            porzioniNelloStrato = porzioniNelloStrato
        });
    }

    public void Carica(DatiSalvataggio dati)
    {
        DatiGirarrosto mio = dati.girarrosti.Find(g => g.id == id);
        Sorvegliato = false;
        if (mio == null) return;

        cottura = mio.cottura;
        Acceso = mio.acceso;
        calore = Acceso ? 1f : 0f;
        porzioniRimaste = Mathf.Clamp(mio.porzioniRimaste, 0, porzioniTotali);
        porzioniNelloStrato = Mathf.Clamp(mio.porzioniNelloStrato, 1, porzioniPerStrato);
        AggiornaDimensione();
    }
}
