using System;
using UnityEngine;

/// <summary>
/// Va sulla telecamera del giocatore. Cerca con un raggio l'oggetto al centro
/// dello schermo e gestisce il tasto E: interagire, raccogliere, posare.
/// </summary>
public class Interazione : MonoBehaviour
{
    [Header("Impostazioni")]
    public float distanzaMassima = 3f;
    public Transform puntoMano;

    [Header("Posa degli oggetti")]
    [Tooltip("Fin dove si può appoggiare un oggetto su una superficie.")]
    [SerializeField] private float distanzaPosa = 2f;

    [Tooltip("Se davanti non c'è nulla, l'oggetto cade a questa distanza.")]
    [SerializeField] private float distanzaCaduta = 1f;

    // Piccolo spazio lasciato tra l'oggetto posato e la superficie
    private const float Margine = 0.01f;

    private OggettoRaccoglibile oggettoInMano;
    private IInteragibile bersaglio;
    private string azioneBersaglio;
    private string informazione;
    private Transform giocatore;
    private readonly Collider[] sovrapposti = new Collider[16];

    public bool HaOggettoInMano => oggettoInMano != null;
    public OggettoRaccoglibile OggettoInMano => oggettoInMano;

    /// <summary>La piadina o il kebab in mano, oppure null.</summary>
    public Kebab KebabInMano { get; private set; }

    /// <summary>La scatola di merce in mano, oppure null.</summary>
    public Scatola ScatolaInMano { get; private set; }

    /// <summary>Vero se al centro dello schermo c'è qualcosa da usare.</summary>
    public bool HaBersaglio => bersaglio != null;

    /// <summary>Testo da mostrare in alto a destra (vuoto se non c'è nulla da fare).</summary>
    public string SuggerimentoAttuale { get; private set; } = "";

    /// <summary>Se non è null, un'altra modalità usa i comandi e mostra questo testo al posto del suggerimento.</summary>
    public string TestoModalita { get; set; }

    /// <summary>Avvisa l'interfaccia quando il suggerimento cambia.</summary>
    public event Action<string> SuggerimentoCambiato;

    private void Awake()
    {
        CharacterController controller = GetComponentInParent<CharacterController>();
        giocatore = controller != null ? controller.transform : transform;
    }

    private void Update()
    {
        if (TestoModalita != null)
        {
            bersaglio = null;
            MostraTesto(TestoModalita);
            return;
        }

        CercaBersaglio();

        // Con il cursore libero (dopo ESC) il gioco non riceve comandi
        if (!InputGioco.MenuAperto && Cursor.lockState == CursorLockMode.Locked && InputGioco.InteragisciPremuto)
        {
            if (bersaglio != null) bersaglio.Interagisci(this);
            else if (HaOggettoInMano) PosaOggetto();

            CercaBersaglio(); // Aggiorna subito il testo dopo l'azione
        }

        AggiornaSuggerimento();
    }

    private void CercaBersaglio()
    {
        bersaglio = null;
        azioneBersaglio = null;
        informazione = null;

        Ray raggio = new Ray(transform.position, transform.forward);
        if (Physics.Raycast(raggio, out RaycastHit colpito, distanzaMassima,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            IInteragibile trovato = colpito.collider.GetComponentInParent<IInteragibile>();
            azioneBersaglio = trovato?.Suggerimento(this);
            if (azioneBersaglio != null) bersaglio = trovato;
            informazione = colpito.collider.GetComponentInParent<IInformazione>()?.Informazione;
        }
    }

    private void AggiornaSuggerimento()
    {
        string testo = "";
        if (bersaglio != null) testo = "[E] " + azioneBersaglio;
        else if (HaOggettoInMano) testo = "[E] Posa " + oggettoInMano.Nome;

        // Sotto: informazioni su ciò che si sta guardando
        if (!string.IsNullOrEmpty(informazione)) testo += (testo.Length > 0 ? "\n" : "") + informazione;

        // Ultima riga: cosa contiene l'oggetto in mano
        if (HaOggettoInMano && !string.IsNullOrEmpty(oggettoInMano.Descrizione))
        {
            testo += "\n" + oggettoInMano.Nome + ": " + oggettoInMano.Descrizione;
        }

        MostraTesto(testo);
    }

    private void MostraTesto(string testo)
    {
        if (testo == SuggerimentoAttuale) return;
        SuggerimentoAttuale = testo;
        SuggerimentoCambiato?.Invoke(testo);
    }

    /// <summary>Prende in mano un oggetto, se la mano è libera.</summary>
    public void Prendi(OggettoRaccoglibile oggetto)
    {
        if (HaOggettoInMano || oggetto == null) return;

        if (puntoMano == null)
        {
            Debug.LogError("Interazione: assegna 'Punto Mano' nell'Inspector.", this);
            return;
        }

        oggettoInMano = oggetto;
        KebabInMano = oggetto.GetComponent<Kebab>();
        ScatolaInMano = oggetto.GetComponent<Scatola>();
        oggetto.AttaccaA(this, puntoMano);
        GestoreSuoni.Riproduci(ScatolaInMano != null ? Suono.Scatola : Suono.Raccogli, puntoMano.position);
    }

    /// <summary>Dimentica l'oggetto in mano senza posarlo (usato dal caricamento).</summary>
    public void SvuotaMano()
    {
        oggettoInMano = null;
        KebabInMano = null;
        ScatolaInMano = null;
    }

    private void PosaOggetto()
    {
        // L'oggetto resta dritto e segue solo la direzione orizzontale del giocatore
        Quaternion rotazione = oggettoInMano.RotazioneDaPosato(Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        Bounds ingombro = oggettoInMano.CalcolaIngombro();

        // Fa scorrere una scatola grande come l'oggetto: si ferma prima di entrare in un muro
        float distanza = distanzaCaduta;
        if (Physics.BoxCast(transform.position, ingombro.extents, transform.forward, out RaycastHit colpito,
                rotazione, distanzaPosa, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            distanza = Mathf.Max(0f, colpito.distance - Margine);
        }

        Vector3 centro = transform.position + transform.forward * distanza;

        if (!SpazioLibero(centro, ingombro.extents, rotazione))
        {
            Notifiche.MostraErrore("Non c'è spazio per posarlo qui");
            return;
        }

        OggettoRaccoglibile oggetto = oggettoInMano;
        GestoreSuoni.Riproduci(ScatolaInMano != null ? Suono.Scatola : Suono.Posa, centro);
        SvuotaMano();
        oggetto.Rilascia(centro - rotazione * ingombro.center, rotazione);
    }

    private bool SpazioLibero(Vector3 centro, Vector3 mezzaMisura, Quaternion rotazione)
    {
        int quanti = Physics.OverlapBoxNonAlloc(centro, mezzaMisura * 0.95f, sovrapposti, rotazione,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < quanti; i++)
        {
            // Il corpo del giocatore non conta come ostacolo
            if (!sovrapposti[i].transform.IsChildOf(giocatore)) return false;
        }

        return true;
    }
}
