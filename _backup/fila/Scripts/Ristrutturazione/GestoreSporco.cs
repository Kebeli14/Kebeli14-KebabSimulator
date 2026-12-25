using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sporca il locale: al Giorno 0 con rifiuti e macchie ovunque, poi un po' alla volta
/// mentre i clienti vanno e vengono. Le macchie si salvano.
/// </summary>
[DefaultExecutionOrder(50)] // Dopo che mobili e muri si sono registrati
public class GestoreSporco : MonoBehaviour, ISalvabile
{
    [Header("Collegamenti")]
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private GestoreClienti clienti;
    [SerializeField] private Mesh forma;
    [SerializeField] private Material[] varianti;

    [Tooltip("Interno del locale: lo sporco nasce solo qui dentro.")]
    [SerializeField] private Bounds interno;

    [Header("Giorno 0")]
    [SerializeField] private OggettoRaccoglibile[] rifiuti;
    [SerializeField] private int quantiRifiuti = 14;
    [SerializeField] private int macchiePavimento = 8;
    [SerializeField] private int macchieMuri = 5;

    [Header("Durante la giornata")]
    [Tooltip("Probabilità che un cliente servito lasci una macchia.")]
    [SerializeField, Range(0f, 1f)] private float probabilitaMacchia = 0.3f;
    [SerializeField] private int macchieMassime = 12;

    private const float Distacco = 0.004f; // Evita che la macchia sfarfalli con la superficie
    private const int Tentativi = 40;

    private static GestoreSporco istanza;
    private readonly List<Macchia> macchie = new List<Macchia>();

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => istanza = null;

    private static readonly List<Macchia> nessuna = new List<Macchia>();

    public static IReadOnlyList<Macchia> Macchie => istanza != null ? istanza.macchie : nessuna;

    public static int MacchieTotali => istanza != null ? istanza.macchie.Count : 0;

    private void Awake() => istanza = this;

    private void OnEnable()
    {
        GestoreSalvataggio.Registra(this);
        clienti.ClienteServito += ForseSporca;
    }

    private void OnDisable()
    {
        GestoreSalvataggio.Rimuovi(this);
        clienti.ClienteServito -= ForseSporca;
    }

    private void Start()
    {
        bool giornoZero = giornata.Giorno == 0;
        foreach (SuperficieRinnovabile s in SuperficieRinnovabile.Tutte) s.Inizia(giornoZero);
        if (!giornoZero) return;

        for (int i = 0; i < macchiePavimento; i++) SporcaPavimento(Random.Range(0.7f, 1.3f));
        for (int i = 0; i < macchieMuri; i++) SporcaMuro(Random.Range(0.6f, 1.1f));
        for (int i = 0; i < quantiRifiuti && rifiuti.Length > 0; i++) ButtaRifiuto(rifiuti[i % rifiuti.Length]);
    }

    private void ForseSporca(Valutazione v)
    {
        if (macchie.Count < macchieMassime && Random.value < probabilitaMacchia) SporcaPavimento(Random.Range(0.4f, 0.8f));
    }

    // ---------- Creazione ----------

    /// <summary>Cerca un punto di pavimento libero, non coperto da mobili.</summary>
    private bool PuntoLibero(out Vector3 punto)
    {
        for (int i = 0; i < Tentativi; i++)
        {
            Vector3 alto = new Vector3(Random.Range(interno.min.x, interno.max.x), interno.max.y, Random.Range(interno.min.z, interno.max.z));
            if (!Physics.Raycast(alto, Vector3.down, out RaycastHit h, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

            SuperficieRinnovabile s = h.collider.GetComponent<SuperficieRinnovabile>();
            if (s == null || s.Tipo != TipoSuperficie.Pavimento) continue;
            punto = h.point;
            return true;
        }
        punto = Vector3.zero;
        return false;
    }

    private void SporcaPavimento(float misura)
    {
        if (!PuntoLibero(out Vector3 punto)) return;
        Quaternion rotazione = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        Crea(false, Random.Range(0, varianti.Length), punto + Vector3.up * Distacco, rotazione, misura, 1f);
    }

    private void SporcaMuro(float misura)
    {
        for (int i = 0; i < Tentativi; i++)
        {
            Vector3 centro = new Vector3(interno.center.x, Random.Range(0.7f, 2.2f), Random.Range(interno.min.z, interno.max.z));
            float angolo = Random.Range(0f, 360f);
            Vector3 direzione = Quaternion.Euler(0f, angolo, 0f) * Vector3.forward;
            if (!Physics.Raycast(centro, direzione, out RaycastHit h, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

            SuperficieRinnovabile s = h.collider.GetComponent<SuperficieRinnovabile>();
            if (s == null || s.Tipo != TipoSuperficie.Muro || s.Area < 25f) continue;

            Quaternion rotazione = Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            Crea(true, Random.Range(0, varianti.Length), h.point + h.normal * Distacco, rotazione, misura, 1f);
            return;
        }
    }

    private void Crea(bool sulMuro, int variante, Vector3 posizione, Quaternion rotazione, float misura, float quantita)
    {
        GameObject go = new GameObject("Macchia");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(posizione, rotazione);
        go.transform.localScale = new Vector3(misura, misura, 1f);

        go.AddComponent<MeshFilter>().sharedMesh = forma;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = varianti[Mathf.Clamp(variante, 0, varianti.Length - 1)];
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Un po' più piccolo del disegno, che ha i bordi trasparenti
        go.AddComponent<BoxCollider>().size = new Vector3(0.8f, 0.8f, 0.004f);

        Macchia macchia = go.AddComponent<Macchia>();
        macchia.Prepara(this, sulMuro, variante, quantita);
        macchie.Add(macchia);
    }

    private void ButtaRifiuto(OggettoRaccoglibile prefab)
    {
        if (prefab == null) return;
        for (int i = 0; i < Tentativi; i++)
        {
            if (!PuntoLibero(out Vector3 punto)) return;
            Vector3 posto = punto + Vector3.up * 0.35f;
            if (Physics.CheckBox(posto, new Vector3(0.28f, 0.3f, 0.28f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

            OggettoRaccoglibile nuovo = Instantiate(prefab, posto, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            nuovo.name = prefab.name;
            if (nuovo.TryGetComponent(out Scatola scatola)) scatola.Riempi(null, 0);
            Physics.SyncTransforms(); // Il prossimo rifiuto deve già vedere questo
            return;
        }
    }

    public void Togli(Macchia macchia)
    {
        macchie.Remove(macchia);
        Destroy(macchia.gameObject);
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        foreach (Macchia m in macchie)
        {
            dati.macchie.Add(new DatiMacchia
            {
                sulMuro = m.SulMuro,
                variante = m.Variante,
                posizione = m.transform.position,
                rotazione = m.transform.rotation,
                misura = m.transform.localScale.x,
                quantita = m.Quantita
            });
        }
    }

    public void Carica(DatiSalvataggio dati)
    {
        foreach (Macchia m in macchie) Destroy(m.gameObject);
        macchie.Clear();
        foreach (DatiMacchia d in dati.macchie) Crea(d.sulMuro, d.variante, d.posizione, d.rotazione, d.misura, d.quantita);
    }
}
