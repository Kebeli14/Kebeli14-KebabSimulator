using System.Collections.Generic;
using UnityEngine;

/// <summary>Bibita, pizza o patatine da portare al cliente. Quelle da forno cambiano colore cuocendo.</summary>
[RequireComponent(typeof(OggettoRaccoglibile))]
public class Pietanza : MonoBehaviour, IStatoOggetto
{
    [SerializeField] private Piatto piatto;

    [Tooltip("Metà dell'ingombro, per trovarle posto sul bancone.")]
    [SerializeField] private Vector3 mezzaMisura = new Vector3(0.05f, 0.05f, 0.05f);

    [Tooltip("Quanto sta avanti nella mano di chi la porta.")]
    [SerializeField] private float distanzaMano = 0.36f;

    [Header("Cottura")]
    [SerializeField] private Renderer[] daColorare;
    [SerializeField] private Color cruda = Color.white;
    [SerializeField] private Color cotta = Color.white;

    private const float VotoElettrico = 0.95f;
    private const float VotoBruciata = 0.4f;

    private static readonly Color bruciata = new Color(0.08f, 0.06f, 0.05f);
    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private static readonly List<Pietanza> tutte = new List<Pietanza>();

    private float ultimoColore = -1f;
    private string ultimoStato;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutte.Clear();

    /// <summary>Tutte quelle in scena, comprese quelle in forno o in mano a qualcuno.</summary>
    public static IReadOnlyList<Pietanza> Tutte => tutte;

    /// <summary>Vero da quando l'ha presa un cliente.</summary>
    public bool Consegnata { get; set; }

    public Piatto Piatto => piatto;
    public Vector3 MezzaMisura => mezzaMisura;
    public float DistanzaMano => distanzaMano;
    public OggettoRaccoglibile Oggetto { get; private set; }

    /// <summary>0 cruda, 1 perfetta, 2 carbonizzata. Per le bibite non conta.</summary>
    public float Livello { get; private set; }
    public bool ALegna { get; set; }

    public bool Pronta => !piatto.InForno || !Cottura.ECruda(Livello);
    public bool Bruciata => piatto.InForno && Cottura.EBruciata(Livello);

    /// <summary>Quanto piace al cliente, da 0 a 1.</summary>
    public float Voto => !piatto.InForno ? 1f : Bruciata ? VotoBruciata : ALegna ? 1f : VotoElettrico;

    private void Awake()
    {
        Oggetto = GetComponent<OggettoRaccoglibile>();
        Aggiorna();
    }

    private void OnEnable() => tutte.Add(this);
    private void OnDisable() => tutte.Remove(this);

    /// <summary>Avanza la cottura senza superare il massimo del forno.</summary>
    public void Cuoci(float quanto, float massimo)
    {
        Livello = Mathf.Max(Livello, Mathf.Min(Livello + quanto, massimo));
        Aggiorna();
    }

    private void Aggiorna()
    {
        if (!piatto.InForno) return;

        string stato = Cottura.Descrivi(Livello);
        if (stato != ultimoStato)
        {
            ultimoStato = stato;
            Oggetto.Descrivi(null, stato + (Cottura.ECruda(Livello) ? ", va in forno" : ""));
        }

        if (Mathf.Abs(Livello - ultimoColore) < 0.02f) return;
        ultimoColore = Livello;
        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, Livello < 1f ? Color.Lerp(cruda, cotta, Livello) : Color.Lerp(cotta, bruciata, Livello - 1f));
        foreach (Renderer r in daColorare) if (r != null) r.SetPropertyBlock(blocco);
    }

    // ---------- Salvataggio ----------

    public void Scrivi(DatiOggetto dati)
    {
        dati.cotturaCarne = Livello;
        dati.aLegna = ALegna;
    }

    public void Leggi(DatiOggetto dati) => Imposta(dati.cotturaCarne, dati.aLegna);

    public void Imposta(float livello, bool aLegna)
    {
        Livello = livello;
        ALegna = aLegna;
        Aggiorna();
    }
}
