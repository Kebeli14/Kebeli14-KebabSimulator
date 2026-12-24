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

    private Rigidbody rb;
    private Collider[] colliders;
    private Transform padreOriginale;
    private Interazione portatore; // null quando nessuno lo tiene in mano

    public string Nome => string.IsNullOrEmpty(nomeVisualizzato) ? name : nomeVisualizzato;
    public string Suggerimento => "Raccogli " + Nome;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        padreOriginale = transform.parent;
    }

    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    // ---------- Interazione ----------

    public bool PuoInteragire(Interazione giocatore) => portatore == null && !giocatore.HaOggettoInMano;

    public void Interagisci(Interazione giocatore) => giocatore.Prendi(this);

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

    private void Sposta(Vector3 posizione, Quaternion rotazione)
    {
        transform.SetPositionAndRotation(posizione, rotazione);
        AttivaCollider(true);

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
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
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogWarning($"{name} non ha un ID e non verrà salvato: usa Kebab Simulator > Prepara scena.", this);
            return;
        }

        dati.oggetti.Add(new DatiOggetto
        {
            id = id,
            posizione = transform.position,
            rotazione = transform.rotation
        });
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
    }
}
