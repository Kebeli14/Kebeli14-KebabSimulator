using UnityEngine;

/// <summary>
/// Va sulla carne dello spiedo. La carne gira e cuoce solo lo strato esterno:
/// ogni strato dà alcune porzioni, poi sotto compare carne ancora cruda.
/// </summary>
public class Girarrosto : MonoBehaviour, IInteragibile, ISalvabile
{
    [Header("Collegamenti")]
    [SerializeField] private Ingrediente carne;
    [SerializeField] private Transform[] partiRotanti;
    [SerializeField] private string id;

    [Header("Rotazione e cottura")]
    [SerializeField] private float gradiAlSecondo = 40f;

    [Tooltip("Secondi perché uno strato crudo raggiunga la cottura ideale.")]
    [SerializeField, Min(1f)] private float secondiCottura = 50f;

    [Header("Quantità")]
    [SerializeField, Min(1)] private int porzioniTotali = 30;
    [SerializeField, Min(1)] private int porzioniPerStrato = 3;

    // Quanto resta sottile la carne quando sta per finire (1 = dimensione piena)
    private const float SpessoreMinimo = 0.35f;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private Renderer disegno;
    private MaterialPropertyBlock blocco;
    private Vector3 scalaPiena;

    private float cottura = 0.8f; // La giornata inizia con la carne quasi pronta
    private int porzioniRimaste;
    private int porzioniNelloStrato;

    private void Awake()
    {
        disegno = GetComponent<Renderer>();
        blocco = new MaterialPropertyBlock();
        scalaPiena = transform.localScale;
        porzioniRimaste = porzioniTotali;
        porzioniNelloStrato = porzioniPerStrato;
        AggiornaDimensione();
    }

    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    private void Update()
    {
        foreach (Transform parte in partiRotanti)
        {
            if (parte != null) parte.Rotate(0f, gradiAlSecondo * Time.deltaTime, 0f, Space.Self);
        }

        if (porzioniRimaste == 0) return;

        cottura = Mathf.Min(cottura + Time.deltaTime / secondiCottura, Cottura.Massima);
        blocco.SetColor(ProprietaColore, Cottura.Colore(cottura));
        disegno.SetPropertyBlock(blocco);
    }

    // ---------- Interazione ----------

    public string Suggerimento(Interazione giocatore)
    {
        if (porzioniRimaste == 0) return "Monta un nuovo spiedo di carne";

        Kebab kebab = giocatore.KebabInMano;
        if (kebab != null && kebab.PuoAggiungere(carne)) return "Taglia la carne (" + Cottura.Descrivi(cottura) + ")";

        // A mani vuote si può solo buttare lo strato bruciato
        if (!giocatore.HaOggettoInMano && Cottura.EBruciata(cottura)) return "Scarta lo strato bruciato";

        return null;
    }

    public void Interagisci(Interazione giocatore)
    {
        if (porzioniRimaste == 0)
        {
            // Per ora è gratis: nella fase 4 la carne si comprerà
            porzioniRimaste = porzioniTotali;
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
