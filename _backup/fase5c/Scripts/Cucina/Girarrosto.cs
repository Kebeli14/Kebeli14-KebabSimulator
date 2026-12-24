using UnityEngine;

/// <summary>
/// Va sulla carne dello spiedo. La carne gira e cuoce solo lo strato esterno:
/// ogni strato dà alcune porzioni, poi sotto compare carne ancora cruda.
/// </summary>
public class Girarrosto : MonoBehaviour, IInteragibile, IInformazione, IScorta, ISalvabile, IUsaIdArredo
{
    [Header("Collegamenti")]
    [SerializeField] private Ingrediente carne;

    [Tooltip("Merce che lo rifornisce.")]
    [SerializeField] private Prodotto prodotto;
    [SerializeField] private Transform[] partiRotanti;
    [SerializeField] private string id;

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

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private Renderer disegno;
    private MaterialPropertyBlock blocco;
    private Vector3 scalaPiena;

    private float cottura = 0.8f; // La giornata inizia con la carne quasi pronta
    private int porzioniRimaste;
    private int porzioniNelloStrato;
    private AudioSource sfrigolio;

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

    public string Informazione => porzioniRimaste == 0
        ? "Carne finita: ordinala al computer"
        : "Carne: " + porzioniRimaste + " porzioni, " + Cottura.Descrivi(cottura);

    private void OnEnable()
    {
        GestoreSalvataggio.Registra(this);
        Magazzino.Registra(this);
    }

    private void OnDisable()
    {
        GestoreSalvataggio.Rimuovi(this);
        Magazzino.Rimuovi(this);
    }

    private void Start() => sfrigolio = GestoreSuoni.CreaCiclo(Suono.Sfrigolio, transform);

    private void Update()
    {
        AggiornaSfrigolio();

        foreach (Transform parte in partiRotanti)
        {
            if (parte != null) parte.Rotate(0f, gradiAlSecondo * Time.deltaTime, 0f, Space.Self);
        }

        if (porzioniRimaste == 0) return;

        cottura = Mathf.Min(cottura + Time.deltaTime / secondiCottura, Cottura.Massima);
        blocco.SetColor(ProprietaColore, Cottura.Colore(cottura));
        disegno.SetPropertyBlock(blocco);
    }

    /// <summary>Più la carne è cotta, più sfrigola. Senza carne sta zitto.</summary>
    private void AggiornaSfrigolio()
    {
        if (sfrigolio == null) return;
        float forza = porzioniRimaste > 0 ? Mathf.Lerp(0.3f, 1f, cottura / Cottura.Massima) : 0f;
        sfrigolio.volume = forza * GestoreSuoni.VolumeDi(Suono.Sfrigolio);
    }

    // ---------- Interazione ----------

    public string Suggerimento(Interazione giocatore)
    {
        // Uno spiedo nuovo si monta solo quando il vecchio è finito
        Scatola scatola = giocatore.ScatolaInMano;
        if (scatola != null)
        {
            bool adatta = porzioniRimaste == 0 && !scatola.Vuota && scatola.Prodotto == prodotto;
            return adatta ? "Monta il nuovo spiedo" : null;
        }

        if (porzioniRimaste == 0) return null;

        Kebab kebab = giocatore.KebabInMano;
        if (kebab != null && kebab.PuoAggiungere(carne)) return "Taglia la carne (" + Cottura.Descrivi(cottura) + ")";

        // A mani vuote si può solo buttare lo strato bruciato
        if (!giocatore.HaOggettoInMano && Cottura.EBruciata(cottura)) return "Scarta lo strato bruciato";

        return null;
    }

    public void Interagisci(Interazione giocatore)
    {
        if (giocatore.ScatolaInMano != null)
        {
            porzioniRimaste = giocatore.ScatolaInMano.Preleva(porzioniTotali);
            GestoreSuoni.Riproduci(Suono.PiazzaMobile, transform.position);
            NuovoStrato();
        }
        else if (giocatore.KebabInMano != null)
        {
            giocatore.KebabInMano.Aggiungi(carne, cottura);
            TogliPorzioni(1);
        }
        else
        {
            TogliPorzioni(porzioniNelloStrato);
            GestoreSuoni.Riproduci(Suono.Carne, transform.position);
        }

        AggiornaDimensione();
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
            porzioniRimaste = porzioniRimaste,
            porzioniNelloStrato = porzioniNelloStrato
        });
    }

    public void Carica(DatiSalvataggio dati)
    {
        DatiGirarrosto mio = dati.girarrosti.Find(g => g.id == id);
        if (mio == null) return;

        cottura = mio.cottura;
        porzioniRimaste = Mathf.Clamp(mio.porzioniRimaste, 0, porzioniTotali);
        porzioniNelloStrato = Mathf.Clamp(mio.porzioniNelloStrato, 1, porzioniPerStrato);
        AggiornaDimensione();
    }
}
