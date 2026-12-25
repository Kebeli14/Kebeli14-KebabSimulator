using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Per i componenti dentro un arredo che si salvano per conto proprio (per esempio il girarrosto).</summary>
public interface IUsaIdArredo
{
    void ImpostaId(string id);
}

/// <summary>
/// Mobile o decorazione che si può spostare in modalità arredo.
/// Quelli senza scheda Arredo fanno parte del locale: si spostano ma non si vendono.
/// </summary>
public class OggettoPiazzabile : MonoBehaviour, ISalvabile
{
    [SerializeField] private Arredo arredo;

    [Tooltip("Usato solo se manca la scheda Arredo.")]
    [SerializeField] private string nome;
    [SerializeField] private SuperficieArredo superficie;

    [Tooltip("Attivo se ci si possono appoggiare sopra vaschette, cassa...")]
    [SerializeField] private bool piano;

    [Tooltip("Parti che cambiano colore.")]
    [SerializeField] private Renderer[] colorabili;
    [SerializeField] private string id;

    private static readonly List<OggettoPiazzabile> tutti = new List<OggettoPiazzabile>();
    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutti.Clear();

    /// <summary>Tutti i mobili presenti adesso nel locale.</summary>
    public static IReadOnlyList<OggettoPiazzabile> Tutti => tutti;

    public Arredo Arredo => arredo;
    public string Nome => arredo != null ? arredo.nome : nome;
    public SuperficieArredo Superficie => superficie;
    public bool EPiano => piano;
    public string Id => id;
    public bool CreatoInGioco { get; private set; }
    public int IndiceColore { get; private set; }
    public Renderer[] Colorabili => colorabili;

    private void Awake()
    {
        // I prefab non hanno un ID: ogni copia comprata ne riceve uno nuovo
        if (string.IsNullOrEmpty(id)) ImpostaIdentita(Guid.NewGuid().ToString("N"), true);
        ImpostaColore(0);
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
    }

    public void ImpostaIdentita(string nuovoId, bool creatoInGioco)
    {
        id = nuovoId;
        CreatoInGioco = creatoInGioco;
        foreach (IUsaIdArredo c in GetComponentsInChildren<IUsaIdArredo>(true)) c.ImpostaId(nuovoId);
    }

    public void ImpostaColore(int indice)
    {
        if (arredo == null || arredo.colori == null || arredo.colori.Length == 0 || colorabili == null) return;

        IndiceColore = Mathf.Clamp(indice, 0, arredo.colori.Length - 1);
        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, arredo.colori[IndiceColore]);
        foreach (Renderer r in colorabili) r.SetPropertyBlock(blocco);
    }

    /// <summary>Toglie l'arredo dal locale. Con definitivo = true non torna più ricaricando la partita.</summary>
    public void Rimuovi(bool definitivo)
    {
        if (definitivo && !CreatoInGioco) GestoreSalvataggio.SegnaEliminato(id);
        gameObject.SetActive(false); // I collider spariscono subito, Destroy agisce a fine frame
        Destroy(gameObject);
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        dati.arredi.Add(new DatiArredo
        {
            id = id,
            codice = arredo != null ? arredo.codice : "",
            creatoInGioco = CreatoInGioco,
            posizione = transform.position,
            rotazione = transform.rotation,
            colore = IndiceColore
        });
    }

    public void Carica(DatiSalvataggio dati)
    {
        DatiArredo mio = dati.arredi.Find(a => a.id == id);
        if (mio == null) return;
        transform.SetPositionAndRotation(mio.posizione, mio.rotazione);
        ImpostaColore(mio.colore);
    }
}
