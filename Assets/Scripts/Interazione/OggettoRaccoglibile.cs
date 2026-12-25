using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Oggetto fisico che il giocatore può prendere in mano, posare e salvare.</summary>
[RequireComponent(typeof(Rigidbody))]
public class OggettoRaccoglibile : MonoBehaviour, IInteragibile, ISalvabile
{
    [Header("Oggetto")]
    [Tooltip("Nome mostrato al giocatore. Se vuoto usa il nome del GameObject.")]
    [SerializeField] private string nomeVisualizzato;

    [Tooltip("Codice unico per il salvataggio. Lo assegna il menu Kebab Simulator > Prepara scena.")]
    [SerializeField] private string id;

    [Tooltip("Tipo usato dal Catalogo per ricreare l'oggetto quando si carica una partita.")]
    [SerializeField] private string tipo;

    [Tooltip("Attivo per cartacce e sacchi: sporcano il locale finché non finiscono nel cestino.")]
    [SerializeField] private bool rifiuto;

    private Rigidbody rb;
    private Collider[] colliders;
    private Transform padreOriginale;
    private Interazione portatore; // null quando nessuno lo tiene in mano

    private string nomeTemporaneo;

    private static readonly List<OggettoRaccoglibile> tutti = new List<OggettoRaccoglibile>();

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutti.Clear();

    public static IReadOnlyList<OggettoRaccoglibile> Tutti => tutti;

    /// <summary>Vero per cartacce, sacchi e scatole vuote.</summary>
    public bool ERifiuto => rifiuto || (TryGetComponent(out Scatola s) && s.Vuota);

    public bool InMano => portatore != null;

    public string Id => id;
    public string Tipo => tipo;

    /// <summary>Vero se è nato durante la partita e non era nella scena di partenza.</summary>
    public bool CreatoInGioco { get; private set; }

    /// <summary>Dettagli da mostrare quando è in mano, per esempio gli ingredienti.</summary>
    public string Descrizione { get; private set; } = "";

    public string Nome
    {
        get
        {
            if (!string.IsNullOrEmpty(nomeTemporaneo)) return nomeTemporaneo;
            return string.IsNullOrEmpty(nomeVisualizzato) ? name : nomeVisualizzato;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        padreOriginale = transform.parent;

        // I prefab non hanno un ID: ogni copia creata in gioco ne riceve uno nuovo
        if (string.IsNullOrEmpty(id)) ImpostaIdentita(Guid.NewGuid().ToString("N"), true);
    }

    public void ImpostaIdentita(string nuovoId, bool creatoInGioco)
    {
        id = nuovoId;
        CreatoInGioco = creatoInGioco;
    }

    /// <summary>Cambia nome (null = nome normale) e dettagli mostrati al giocatore.</summary>
    public void Descrivi(string nome, string descrizione)
    {
        nomeTemporaneo = nome;
        Descrizione = descrizione;
    }

    private void OnEnable()
    {
        tutti.Add(this);
        GestoreSalvataggio.Registra(this);
    }

    private void OnDisable()
    {
        tutti.Remove(this);
        GestoreSalvataggio.Rimuovi(this);

        // Se sparisce mentre è in mano, la mano deve tornare libera
        if (portatore != null) portatore.SvuotaMano();
        portatore = null;
    }

    /// <summary>Eliminato dal giocatore (cestino, consegna...).</summary>
    public void Elimina()
    {
        if (!CreatoInGioco) GestoreSalvataggio.SegnaEliminato(id);
        Distruggi();
    }

    /// <summary>
    /// Passa dalla mano del giocatore a quella di un cliente. Da qui in poi è solo
    /// scenografia: non si può più raccogliere e non finisce nei salvataggi.
    /// </summary>
    public void CediA(Transform mano, Vector3 posizione, Quaternion rotazione)
    {
        if (!CreatoInGioco) GestoreSalvataggio.SegnaEliminato(id);
        enabled = false; // OnDisable lo toglie dai salvataggi e libera la mano del giocatore

        rb.interpolation = RigidbodyInterpolation.None; // Altrimenti la fisica lo trascina indietro rispetto alla mano
        rb.isKinematic = true;
        AttivaCollider(false);
        transform.SetParent(mano, false);
        transform.localPosition = posizione;
        transform.localRotation = rotazione;
    }

    /// <summary>
    /// Il contrario di CediA: torna un oggetto normale, posato nel punto indicato. Resta fermo
    /// lì, senza fisica, finché qualcuno non lo prende: così non può cadere né girarsi.
    /// Con fermo = false invece può cadere, come quando lo posa il giocatore.
    /// </summary>
    public void TornaLibero(Vector3 posizione, Quaternion rotazione, bool fermo = true)
    {
        transform.SetParent(null, false); // Senza ereditare la scala di chi lo teneva
        enabled = true;
        Sposta(posizione, rotazione);
        rb.isKinematic = fermo;
    }

    /// <summary>Toglie l'oggetto dalla scena senza registrarlo come eliminato.</summary>
    public void Distruggi()
    {
        gameObject.SetActive(false); // OnDisable scatta subito, Destroy solo a fine frame
        Destroy(gameObject);
    }

    // ---------- Interazione ----------

    public string Suggerimento(Interazione giocatore)
    {
        if (portatore != null) return null;
        if (!giocatore.HaOggettoInMano) return "Raccogli " + Nome;
        return DaVersare(giocatore) != null ? "Versa la carne sulla piadina" : null;
    }

    public void Interagisci(Interazione giocatore)
    {
        PiattoCarne piatto = DaVersare(giocatore);
        if (piatto != null) piatto.Versa(GetComponent<Kebab>());
        else giocatore.Prendi(this);
    }

    /// <summary>Il piatto del giocatore, se questa è una piadina su cui può versare la carne.</summary>
    private PiattoCarne DaVersare(Interazione giocatore)
    {
        PiattoCarne piatto = PiattoCarne.InMano;
        return giocatore.HaOggettoInMano && piatto != null && TryGetComponent(out Kebab k) && piatto.PuoVersare(k) ? piatto : null;
    }

    /// <summary>Come va appoggiato: il kebab incartato sdraiato, perché in piedi cadrebbe.</summary>
    public Quaternion RotazioneDaPosato(Quaternion direzione)
    {
        return TryGetComponent(out Kebab k) && k.Incartato ? direzione * Quaternion.Euler(90f, 0f, 0f) : direzione;
    }

    /// <summary>Metà dell'ingombro una volta posato da RotazioneDaPosato.</summary>
    public Vector3 MezzaMisuraDaPosato => TryGetComponent(out Pietanza p) ? p.MezzaMisura : new Vector3(0.055f, 0.055f, 0.14f);

    /// <summary>Attacca l'oggetto alla mano. Chiamato da Interazione.</summary>
    public void AttaccaA(Interazione giocatore, Transform mano)
    {
        portatore = giocatore;

        rb.interpolation = RigidbodyInterpolation.None;
        rb.isKinematic = true;
        AttivaCollider(false); // In mano non deve urtare il giocatore né gli altri oggetti

        transform.SetParent(mano);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    /// <summary>Stacca l'oggetto dalla mano e lo mette nel punto indicato.</summary>
    public void Rilascia(Vector3 posizione, Quaternion rotazione)
    {
        portatore = null;
        transform.SetParent(padreOriginale);
        Sposta(posizione, rotazione);
    }

    /// <summary>Mette l'oggetto, fermo, nel punto indicato.</summary>
    public void Sposta(Vector3 posizione, Quaternion rotazione)
    {
        // La fisica ricorda ancora la posizione nella mano: senza questi passaggi
        // l'oggetto può ripartire da lì, invece che dal punto in cui viene posato
        rb.interpolation = RigidbodyInterpolation.None;
        transform.SetPositionAndRotation(posizione, rotazione);
        rb.position = posizione;
        rb.rotation = rotazione;
        AttivaCollider(true);
        Physics.SyncTransforms();

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    private void AttivaCollider(bool attivo)
    {
        foreach (Collider c in colliders) c.enabled = attivo;
    }

    /// <summary>
    /// Ingombro dell'oggetto non ruotato, rispetto al suo centro.
    /// Si basa sulle mesh, quindi funziona anche con i collider spenti.
    /// </summary>
    public Bounds CalcolaIngombro()
    {
        Matrix4x4 versoLocale = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
        Bounds totale = new Bounds(Vector3.zero, Vector3.zero);
        bool primo = true;

        foreach (MeshFilter filtro in GetComponentsInChildren<MeshFilter>())
        {
            if (filtro.sharedMesh == null) continue;

            Matrix4x4 matrice = versoLocale * filtro.transform.localToWorldMatrix;
            Bounds b = filtro.sharedMesh.bounds;

            // Trasforma gli 8 angoli della mesh e li include nell'ingombro
            for (int i = 0; i < 8; i++)
            {
                Vector3 segno = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                Vector3 angolo = matrice.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, segno));

                if (primo)
                {
                    totale = new Bounds(angolo, Vector3.zero);
                    primo = false;
                }
                else
                {
                    totale.Encapsulate(angolo);
                }
            }
        }

        return totale;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        DatiOggetto mio = new DatiOggetto
        {
            id = id,
            tipo = tipo,
            creatoInGioco = CreatoInGioco,
            posizione = transform.position,
            rotazione = transform.rotation
        };

        foreach (IStatoOggetto stato in GetComponents<IStatoOggetto>()) stato.Scrivi(mio);
        dati.oggetti.Add(mio);
    }

    public void Carica(DatiSalvataggio dati)
    {
        DatiOggetto mio = dati.oggetti.Find(o => o.id == id);
        if (mio == null) return;

        // Se è in mano, prima lo toglie al giocatore
        if (portatore != null)
        {
            portatore.SvuotaMano();
            Rilascia(mio.posizione, mio.rotazione);
        }
        else
        {
            Sposta(mio.posizione, mio.rotazione);
        }

        foreach (IStatoOggetto stato in GetComponents<IStatoOggetto>()) stato.Leggi(mio);
    }
}
