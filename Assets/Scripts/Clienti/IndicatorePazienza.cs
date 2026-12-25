using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Faccina sopra la testa di chi è in fila. Da verde e sorridente diventa gialla e poi rossa
/// e imbronciata; l'anello intorno si svuota insieme alla pazienza. Quando sta per finire pulsa.
/// </summary>
[RequireComponent(typeof(Cliente))]
public class IndicatorePazienza : MonoBehaviour
{
    [SerializeField] private Material materiale;
    [SerializeField] private float altezza = 2.12f;
    [SerializeField, Min(0.1f)] private float grandezza = 1f;

    [Header("Colori")]
    [SerializeField] private Color contento = new Color(0.25f, 0.82f, 0.32f);
    [SerializeField] private Color incerto = new Color(1f, 0.8f, 0.15f);
    [SerializeField] private Color arrabbiato = new Color(0.95f, 0.2f, 0.14f);

    // Misure in metri
    private const float RaggioFaccia = 0.082f;
    private const float AnelloDentro = 0.094f;
    private const float AnelloFuori = 0.116f;
    private const float RaggioOcchio = 0.012f;
    private const float MezzaBocca = 0.042f;
    private const float SogliaAllarme = 0.25f;
    private const int Lati = 40;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");
    private static readonly Color scuro = new Color(0.08f, 0.07f, 0.06f);

    private Cliente cliente;
    private Transform vista;
    private Transform radice;
    private Renderer faccia;
    private Renderer anello;
    private Mesh formaFaccia;
    private Mesh formaAnello;
    private Mesh formaFondo;
    private Mesh formaTratti;
    private MaterialPropertyBlock blocco;
    private float disegnata = -1f; // Pazienza dell'ultimo disegno

    private readonly List<Vector3> vertici = new List<Vector3>();
    private readonly List<int> triangoli = new List<int>();

    private void Awake() => cliente = GetComponent<Cliente>();

    private void LateUpdate()
    {
        bool visibile = cliente.EInCoda && (cliente.StatoAttuale == Cliente.Stato.InFila
            || cliente.StatoAttuale == Cliente.Stato.VuoleOrdinare || cliente.StatoAttuale == Cliente.Stato.AspettaKebab);
        if (radice == null)
        {
            if (!visibile) return; // I passanti non ne hanno bisogno
            Crea();
        }
        if (radice.gameObject.activeSelf != visibile) radice.gameObject.SetActive(visibile);
        if (!visibile) return;

        if (vista == null)
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            vista = camera.transform;
        }

        // Sempre girata verso il giocatore, con un leggero galleggiamento
        float p = cliente.Pazienza;
        float battito = p < SogliaAllarme ? 1f + 0.14f * Mathf.Sin(Time.time * 9f) : 1f;
        radice.SetPositionAndRotation(transform.position + Vector3.up * (altezza + Mathf.Sin(Time.time * 2f) * 0.012f), vista.rotation);
        radice.localScale = Vector3.one * (grandezza * battito);

        if (Mathf.Abs(p - disegnata) < 0.01f) return;
        disegnata = p;
        Ridisegna(p);
    }

    private void OnDestroy()
    {
        // Le forme create a mano non le elimina Unity
        if (radice == null) return;
        Destroy(radice.gameObject);
        Destroy(formaFaccia);
        Destroy(formaAnello);
        Destroy(formaFondo);
        Destroy(formaTratti);
    }

    // ---------- Disegno ----------

    private void Crea()
    {
        // Fuori dal cliente, che ha una scala diversa in altezza e larghezza
        radice = new GameObject("Pazienza").transform;
        blocco = new MaterialPropertyBlock();
        formaFondo = new Mesh();
        formaFaccia = new Mesh();
        formaAnello = new Mesh();
        formaTratti = new Mesh();

        Cerchio(Vector2.zero, AnelloFuori + 0.008f);
        Applica(formaFondo);
        Cerchio(Vector2.zero, RaggioFaccia);
        Applica(formaFaccia);

        // Ogni strato un po' più vicino a chi guarda
        Colora(Strato("Fondo", formaFondo, 0f), scuro);
        anello = Strato("Anello", formaAnello, -0.003f);
        faccia = Strato("Faccia", formaFaccia, -0.003f);
        Colora(Strato("Tratti", formaTratti, -0.006f), scuro);
    }

    private Renderer Strato(string nome, Mesh forma, float z)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(radice, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);
        go.AddComponent<MeshFilter>().sharedMesh = forma;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = materiale;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return r;
    }

    private void Colora(Renderer r, Color colore)
    {
        blocco.SetColor(ProprietaColore, colore);
        r.SetPropertyBlock(blocco);
    }

    private void Ridisegna(float p)
    {
        Color colore = p > 0.5f ? Color.Lerp(incerto, contento, (p - 0.5f) * 2f) : Color.Lerp(arrabbiato, incerto, p * 2f);
        Colora(faccia, colore);
        Colora(anello, colore);

        // Anello: parte dall'alto e si accorcia
        int passi = Mathf.Max(1, Mathf.CeilToInt(Lati * p));
        for (int i = 0; i <= passi; i++)
        {
            float a = Mathf.PI * 2f * p * i / passi;
            Vector3 verso = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            Coppia(verso * AnelloDentro, verso * AnelloFuori, i > 0);
        }
        Applica(formaAnello);

        // Occhi e bocca, che da sorriso si rovescia
        Cerchio(new Vector2(-0.03f, 0.024f), RaggioOcchio);
        Cerchio(new Vector2(0.03f, 0.024f), RaggioOcchio);
        float curva = Mathf.Clamp((p - 0.45f) * 2.5f, -1f, 1f);
        const int tratti = 10;
        for (int i = 0; i <= tratti; i++)
        {
            float t = i / (float)tratti * 2f - 1f;
            float y = -0.03f + curva * 0.024f * (t * t - 0.5f);
            Coppia(new Vector3(t * MezzaBocca, y - 0.005f, 0f), new Vector3(t * MezzaBocca, y + 0.005f, 0f), i > 0);
        }
        Applica(formaTratti);
    }

    /// <summary>Aggiunge un tratto di striscia, collegandolo al precedente.</summary>
    private void Coppia(Vector3 a, Vector3 b, bool collega)
    {
        int n = vertici.Count;
        vertici.Add(a);
        vertici.Add(b);
        if (!collega) return;
        triangoli.AddRange(new[] { n - 2, n - 1, n, n, n - 1, n + 1 });
    }

    private void Cerchio(Vector2 centro, float raggio)
    {
        int n = vertici.Count;
        vertici.Add(new Vector3(centro.x, centro.y, 0f));
        for (int i = 0; i <= Lati; i++)
        {
            float a = Mathf.PI * 2f * i / Lati;
            vertici.Add(new Vector3(centro.x + Mathf.Sin(a) * raggio, centro.y + Mathf.Cos(a) * raggio, 0f));
            if (i > 0) triangoli.AddRange(new[] { n, n + i, n + i + 1 });
        }
    }

    private void Applica(Mesh forma)
    {
        forma.Clear();
        forma.SetVertices(vertici);
        forma.SetTriangles(triangoli, 0);
        forma.RecalculateBounds();
        vertici.Clear();
        triangoli.Clear();
    }
}
