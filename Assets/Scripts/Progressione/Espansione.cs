using UnityEngine;

/// <summary>
/// Spazio in più che si compra: mostra un gruppo di oggetti prima dell'acquisto e un altro dopo.
/// Si carica prima di tutto il resto, perché muri e mobili dentro devono già esistere.
/// </summary>
public abstract class Espansione : MonoBehaviour, ISalvabile, ICaricaPerPrimo
{
    [Header("Collegamenti")]
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private NavigazioneLocale navigazione;
    [SerializeField] private Reputazione reputazione;

    [Tooltip("Pavimento da attivare con l'acquisto, se è fuori dal gruppo sbloccato.")]
    [SerializeField] private AreaArredabile area;

    [Tooltip("Visibile finché non è comprata.")]
    [SerializeField] private GameObject bloccato;

    [Tooltip("Visibile dopo l'acquisto.")]
    [SerializeField] private GameObject sbloccato;

    [Tooltip("Pezzi del locale che spariscono con l'acquisto, per esempio un muro da aprire.")]
    [SerializeField] private GameObject[] altriBloccati;

    [Header("Acquisto")]
    [Tooltip("Prezzo in centesimi.")]
    [SerializeField, Min(0)] private int prezzo = 30000;
    [SerializeField, Range(0f, 5f)] private float stelleMinime;

    public bool Comprata { get; private set; }
    public int Prezzo => prezzo;
    public float StelleMinime => stelleMinime;

    public abstract string Nome { get; }
    public abstract string Descrizione { get; }

    /// <summary>Altro motivo per cui non si può comprare adesso, oppure null.</summary>
    protected virtual string Impedimento() => null;

    private void Awake() => Applica(false);
    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    private void Applica(bool comprata)
    {
        Comprata = comprata;
        if (bloccato != null) bloccato.SetActive(!comprata);
        if (sbloccato != null) sbloccato.SetActive(comprata);
        if (area != null) area.enabled = comprata;
        if (altriBloccati == null) return;
        foreach (GameObject g in altriBloccati) if (g != null) g.SetActive(!comprata);
    }

    public void Compra()
    {
        if (Comprata) return;

        string motivo = null;
        if (reputazione != null && reputazione.Stelle < stelleMinime) motivo = "Servono " + Reputazione.Scrivi(stelleMinime) + " stelle";
        else if (portafoglio.Centesimi < prezzo) motivo = "Ti mancano " + Euro.Formatta(prezzo - portafoglio.Centesimi); // Il fido qui non vale
        else motivo = Impedimento();

        if (motivo != null || !portafoglio.Spendi(prezzo))
        {
            Notifiche.MostraErrore(motivo ?? "Soldi insufficienti");
            return;
        }

        Applica(true);
        navigazione.Ricostruisci(); // Si aprono passaggi nuovi
        GestoreSuoni.Riproduci(Suono.ObiettivoFatto);
        Notifiche.Mostra(Nome + ": è tuo! Arredalo con [B]");
    }

    protected abstract void ScriviStato(DatiSalvataggio dati, bool comprata);
    protected abstract bool LeggiStato(DatiSalvataggio dati);

    public void Salva(DatiSalvataggio dati) => ScriviStato(dati, Comprata);
    public void Carica(DatiSalvataggio dati) => Applica(LeggiStato(dati));
}
