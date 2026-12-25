using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Muro, soffitto o pavimento a forma di parallelepipedo, che si può dipingere o ripavimentare.
/// La texture si ripete in base ai metri veri, quindi non si stira sui muri lunghi.
/// </summary>
public class SuperficieRinnovabile : MonoBehaviour, ISalvabile
{
    [SerializeField] private TipoSuperficie tipo;
    [SerializeField] private string id;

    [Tooltip("Aspetto al Giorno 0.")]
    [SerializeField] private Finitura finituraVecchia;

    [Tooltip("Aspetto se si salta il Giorno 0.")]
    [SerializeField] private Finitura finituraNormale;

    [Tooltip("Muro di cui prende il posto: ne riprende il colore. Può restare vuoto.")]
    [SerializeField] private SuperficieRinnovabile sostituisce;

    private static readonly List<SuperficieRinnovabile> tutte = new List<SuperficieRinnovabile>();
    private static readonly int ScalaTexture = Shader.PropertyToID("_BaseMap_ST");
    private const float SpessoreMano = 0.003f; // Quanto sporge la mano nuova mentre si dipinge

    private MeshRenderer disegno;
    private Transform manoNuova;
    private MeshRenderer disegnoManoNuova;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutte.Clear();

    public static IReadOnlyList<SuperficieRinnovabile> Tutte => tutte;

    public TipoSuperficie Tipo => tipo;
    public Finitura Finitura { get; private set; }

    private Vector3 Misure => transform.lossyScale;
    private bool Orizzontale => Misure.y < Misure.x && Misure.y < Misure.z;

    /// <summary>Metri quadri della faccia principale.</summary>
    public float Area => Orizzontale ? Misure.x * Misure.z : Mathf.Max(Misure.x, Misure.z) * Misure.y;

    public int Costo(Finitura f) => Mathf.RoundToInt(Area * f.prezzoAlMetro / 10f) * 10;

    private void Awake() => disegno = GetComponent<MeshRenderer>();

    private void OnEnable()
    {
        tutte.Add(this);
        GestoreSalvataggio.Registra(this);
    }

    private void OnDisable()
    {
        tutte.Remove(this);
        GestoreSalvataggio.Rimuovi(this);
    }

    // Le superfici delle espansioni compaiono a partita iniziata e nascono già a posto
    private void Start()
    {
        if (Finitura == null) Applica(sostituisce != null && sostituisce.Finitura != null ? sostituisce.Finitura : finituraNormale);
    }

    /// <summary>Stato di partenza di una partita nuova.</summary>
    public void Inizia(bool rovinata) => Applica(rovinata ? finituraVecchia : finituraNormale);

    public void Applica(Finitura f)
    {
        if (f == null) return;
        TogliAnteprima();
        Finitura = f;
        disegno.sharedMaterial = f.materiale;
        Ripeti(disegno, f, 1f);
    }

    /// <summary>Mostra la finitura nuova che avanza lungo la superficie. quota va da 0 a 1.</summary>
    public void MostraAvanzamento(Finitura f, float quota)
    {
        if (manoNuova == null)
        {
            manoNuova = new GameObject("Mano nuova").transform;
            manoNuova.gameObject.AddComponent<MeshFilter>().sharedMesh = GetComponent<MeshFilter>().sharedMesh;
            disegnoManoNuova = manoNuova.gameObject.AddComponent<MeshRenderer>();
        }

        quota = Mathf.Clamp(quota, 0.001f, 1f);
        Vector3 m = Misure;
        bool lungoX = m.x >= m.z;
        Vector3 scala = m + Vector3.one * (SpessoreMano * 2f);
        Vector3 asse = lungoX ? transform.right : transform.forward;
        float lunghezza = lungoX ? scala.x : scala.z;
        if (lungoX) scala.x *= quota;
        else scala.z *= quota;

        manoNuova.SetPositionAndRotation(transform.position - asse * (lunghezza * (1f - quota) / 2f), transform.rotation);
        manoNuova.localScale = scala;
        disegnoManoNuova.sharedMaterial = f.materiale;
        Ripeti(disegnoManoNuova, f, quota);
    }

    public void TogliAnteprima()
    {
        if (manoNuova == null) return;
        manoNuova.gameObject.SetActive(false);
        Destroy(manoNuova.gameObject);
        manoNuova = null;
    }

    private void Ripeti(Renderer r, Finitura f, float quota)
    {
        Vector3 m = Misure;
        bool lungoX = m.x >= m.z;
        float u, v;
        if (Orizzontale)
        {
            u = m.x * (lungoX ? quota : 1f);
            v = m.z * (lungoX ? 1f : quota);
        }
        else
        {
            u = Mathf.Max(m.x, m.z) * quota;
            v = m.y;
        }

        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetVector(ScalaTexture, new Vector4(u / f.metriPerRipetizione, v / f.metriPerRipetizione, 0f, 0f));
        r.SetPropertyBlock(blocco);
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        if (Finitura != null) dati.superfici.Add(new DatiSuperficie { id = id, finitura = Finitura.codice });
    }

    public void Carica(DatiSalvataggio dati)
    {
        DatiSuperficie mia = dati.superfici.Find(s => s.id == id);
        if (mia == null && sostituisce != null) mia = dati.superfici.Find(s => s.id == sostituisce.id);
        Finitura f = mia != null && GestoreSalvataggio.Catalogo != null ? GestoreSalvataggio.Catalogo.TrovaFinitura(mia.finitura) : null;

        // I salvataggi precedenti alla ristrutturazione non hanno questo dato: locale già a posto
        Applica(f != null ? f : finituraNormale);
    }
}
