using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Porta d'ingresso a due ante. Con E si apre o si chiude il locale al pubblico.
/// Resta spalancata finché ci sono clienti; a locale chiuso si apre da sola
/// quando il giocatore si avvicina e si richiude dietro di lui.
/// </summary>
public class PortaLocale : MonoBehaviour, IInteragibile
{
    [Header("Collegamenti")]
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private GestoreClienti clienti;
    [SerializeField] private CharacterController giocatore;
    [SerializeField] private GestorePersonale personale;

    [Tooltip("Cardini delle ante: ruotano loro, non i vetri.")]
    [SerializeField] private Transform antaSinistra;
    [SerializeField] private Transform antaDestra;

    [Header("Targa appesa alla porta")]
    [SerializeField] private Renderer targa;
    [SerializeField] private Text[] scritte;

    [Header("Movimento")]
    [SerializeField] private float angoloAperta = 95f;
    [SerializeField] private float gradiAlSecondo = 160f;
    [SerializeField] private float distanzaAutomatica = 1.2f;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");
    private static readonly Color rosso = new Color(0.72f, 0.12f, 0.1f);
    private static readonly Color arancio = new Color(0.85f, 0.5f, 0.08f);
    private static readonly Color verde = new Color(0.12f, 0.5f, 0.18f);

    private float angolo;          // Positivo = verso l'interno (+Z della porta)
    private float versoApertura = 1f;
    private MaterialPropertyBlock blocco;
    private Collider colliderSinistra;
    private Collider colliderDestra;

    private void Awake()
    {
        blocco = new MaterialPropertyBlock();
        colliderSinistra = antaSinistra.GetComponent<Collider>();
        colliderDestra = antaDestra.GetComponent<Collider>();
    }

    /// <summary>Vero se il pezzo indicato fa parte di un'anta (e quindi si muove).</summary>
    public bool EUnAnta(Transform pezzo) => pezzo.IsChildOf(antaSinistra) || pezzo.IsChildOf(antaDestra);

    private void Update()
    {
        // Le ante in movimento non devono spingere né bloccare il giocatore. Va ripetuto perché
        // Unity dimentica l'impostazione quando il CharacterController viene spento (caricamento).
        Physics.IgnoreCollision(colliderSinistra, giocatore);
        Physics.IgnoreCollision(colliderDestra, giocatore);

        float prima = angolo;
        angolo = Mathf.MoveTowards(angolo, AngoloDesiderato(), gradiAlSecondo * Time.deltaTime);
        if (prima == 0f && angolo != 0f) GestoreSuoni.Riproduci(Suono.PortaApri, transform.position);
        else if (prima != 0f && angolo == 0f) GestoreSuoni.Riproduci(Suono.PortaChiudi, transform.position);
        antaSinistra.localRotation = Quaternion.Euler(0f, -angolo, 0f);
        antaDestra.localRotation = Quaternion.Euler(0f, angolo, 0f);
        AggiornaTarga();
        SuonaCampanello();
    }

    /// <summary>Suona una volta per ogni cliente che varca la soglia entrando.</summary>
    private void SuonaCampanello()
    {
        foreach (Cliente c in clienti.InScena)
        {
            if (c == null || c.EntratoNelLocale || c.StatoAttuale == Cliente.Stato.SeNeVa) continue;
            if (transform.InverseTransformPoint(c.transform.position).z < 0f) continue; // Ancora in strada

            c.EntratoNelLocale = true;
            GestoreSuoni.Riproduci(Suono.Campanello, transform.position + Vector3.up * 2.4f);
        }
    }

    private float AngoloDesiderato()
    {
        // Con il pubblico dentro la porta resta aperta verso l'interno
        if (giornata.StatoAttuale != GestoreGiornata.Stato.Chiuso || clienti.CiSonoClienti
            || (personale != null && personale.CeQualcuno)) return angoloAperta;

        Vector3 g = transform.InverseTransformPoint(giocatore.transform.position);
        bool vicino = Mathf.Abs(g.z) < distanzaAutomatica && Mathf.Abs(g.x) < distanzaAutomatica;
        if (!vicino) return 0f;

        // Si apre dalla parte opposta al giocatore. Il verso si decide solo da chiusa,
        // altrimenti cambierebbe mentre la attraversa.
        if (Mathf.Abs(angolo) < 1f) versoApertura = g.z > 0f ? -1f : 1f;
        return angoloAperta * versoApertura;
    }

    private void AggiornaTarga()
    {
        string testo = "CHIUSO";
        Color colore = rosso;
        if (giornata.StatoAttuale == GestoreGiornata.Stato.Aperto)
        {
            testo = "APERTO";
            colore = verde;
        }
        else if (giornata.StatoAttuale == GestoreGiornata.Stato.InChiusura)
        {
            colore = arancio; // Non entra più nessuno, ma si servono gli ultimi
        }

        foreach (Text t in scritte)
        {
            if (t.text != testo) t.text = testo;
        }
        blocco.SetColor(ProprietaColore, colore);
        targa.SetPropertyBlock(blocco);
    }

    // ---------- Interazione ----------

    public string Suggerimento(Interazione chi)
    {
        switch (giornata.StatoAttuale)
        {
            case GestoreGiornata.Stato.Chiuso: return "Apri il locale (giorno " + Mathf.Max(1, giornata.Giorno) + ")";
            case GestoreGiornata.Stato.Aperto: return "Chiudi il locale in anticipo";
            default: return null;
        }
    }

    public void Interagisci(Interazione chi)
    {
        if (giornata.StatoAttuale == GestoreGiornata.Stato.Chiuso) giornata.Apri();
        else giornata.Chiudi();
    }
}
