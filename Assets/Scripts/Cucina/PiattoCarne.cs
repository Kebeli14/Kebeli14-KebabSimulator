using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Piatto di metallo per la carne. Con il piatto in mano si taglia dallo spiedo, poi si versa
/// una porzione per volta sulla piadina appoggiata.
/// </summary>
[RequireComponent(typeof(OggettoRaccoglibile))]
public class PiattoCarne : MonoBehaviour, IStatoOggetto
{
    [SerializeField] private Ingrediente carne;

    [Tooltip("Attrezzo con cui si taglia: solo la forma.")]
    [SerializeField] private Transform affettatrice;
    [SerializeField, Min(1)] private int capienza = 6;

    private const int PezziPerPorzione = 6;
    private static readonly Vector2 area = new Vector2(0.12f, 0.065f); // Metà del fondo del piatto
    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private OggettoRaccoglibile oggetto;
    private Transform mucchio;
    private float sommaCotture;

    /// <summary>Quello che il giocatore ha in mano, oppure null.</summary>
    public static PiattoCarne InMano { get; private set; }

    public Ingrediente Carne => carne;
    public Transform Affettatrice => affettatrice;
    public int Porzioni { get; private set; }
    public int Capienza => capienza;
    public bool Pieno => Porzioni >= capienza;
    public float CotturaMedia => Porzioni > 0 ? sommaCotture / Porzioni : 0f;
    public OggettoRaccoglibile Oggetto => oggetto;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => InMano = null;

    private void Awake()
    {
        oggetto = GetComponent<OggettoRaccoglibile>();
        Aggiorna();
    }

    private void OnDisable()
    {
        if (InMano == this) InMano = null;
    }

    private void Update()
    {
        if (oggetto.InMano) InMano = this;
        else if (InMano == this) InMano = null;
    }

    public void Aggiungi(float cottura)
    {
        if (Pieno) return;
        Porzioni++;
        sommaCotture += cottura;
        Aggiorna();
    }

    public bool PuoVersare(Kebab kebab) => Porzioni > 0 && kebab != null && kebab.PuoAggiungere(carne);

    /// <summary>Fa scivolare una porzione sulla piadina.</summary>
    public void Versa(Kebab kebab)
    {
        if (!PuoVersare(kebab)) return;
        float cottura = CotturaMedia;
        PezziInVolo.Lancia(carne, Cottura.Colore(cottura), transform.position + Vector3.up * 0.02f, kebab.transform.position + Vector3.up * 0.02f, 10, 0.3f, 0.06f, 0.09f);
        kebab.Aggiungi(carne, cottura);
        TogliUna();
    }

    /// <summary>Toglie una porzione e ne restituisce la cottura.</summary>
    public float TogliUna()
    {
        float cottura = CotturaMedia;
        sommaCotture -= cottura;
        Porzioni = Mathf.Max(0, Porzioni - 1);
        Aggiorna();
        return cottura;
    }

    public void Svuota()
    {
        Porzioni = 0;
        sommaCotture = 0f;
        Aggiorna();
    }

    // ---------- Aspetto ----------

    private void Aggiorna()
    {
        if (Porzioni == 0) sommaCotture = 0f;
        oggetto.Descrivi(null, Porzioni == 0 ? "vuoto: taglia la carne dallo spiedo"
            : Porzioni + (Porzioni == 1 ? " porzione, " : " porzioni, ") + Cottura.Descrivi(CotturaMedia));

        if (mucchio != null)
        {
            mucchio.gameObject.SetActive(false);
            mucchio.SetParent(null);
            Destroy(mucchio.gameObject);
        }
        mucchio = new GameObject("Carne").transform;
        mucchio.SetParent(transform, false);

        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, Cottura.Colore(CotturaMedia));
        System.Random caso = new System.Random(5); // Sempre uguale, così il mucchio cresce senza saltare
        for (int i = 0; i < Porzioni * PezziPerPorzione; i++)
        {
            float quota = i / (float)(capienza * PezziPerPorzione);
            Transform t = new GameObject("Fettina").transform;
            t.SetParent(mucchio, false);
            t.localPosition = new Vector3(((float)caso.NextDouble() * 2f - 1f) * area.x * (1f - quota * 0.5f), 0.002f + quota * 0.045f,
                ((float)caso.NextDouble() * 2f - 1f) * area.y * (1f - quota * 0.5f));
            t.localRotation = Quaternion.Euler(caso.Next(-20, 21), caso.Next(0, 360), caso.Next(-20, 21));
            t.localScale = carne.dimensionePezzo;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = carne.mesh;
            MeshRenderer r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = carne.materiale;
            r.SetPropertyBlock(blocco);
        }
    }

    // ---------- Salvataggio ----------

    public void Scrivi(DatiOggetto dati)
    {
        dati.quantita = Porzioni;
        dati.cotturaCarne = CotturaMedia;
    }

    public void Leggi(DatiOggetto dati)
    {
        Porzioni = Mathf.Clamp(dati.quantita, 0, capienza);
        sommaCotture = dati.cotturaCarne * Porzioni;
        Aggiorna();
    }
}
