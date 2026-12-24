using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Assunzioni, turni e stipendi. I dipendenti arrivano quando il locale apre, se ne vanno
/// alla chiusura e si pagano a fine giornata.
/// </summary>
[RequireComponent(typeof(GestoreGiornata), typeof(GestoreClienti), typeof(Portafoglio))]
public class GestorePersonale : MonoBehaviour, ISalvabile
{
    [Serializable]
    public class Ruolo
    {
        public string codice;
        public string nome;
        public string descrizione;

        [Tooltip("Stipendio al giorno, in centesimi.")]
        [Min(0)] public int stipendio;
        public Dipendente prefab;
    }

    [SerializeField] private Ruolo[] ruoli;
    [SerializeField] private Transform bancone;

    [Tooltip("Dove compaiono all'apertura, dentro la porta.")]
    [SerializeField] private Transform ingresso;

    [Tooltip("Dove aspetta chi non ha niente da fare.")]
    [SerializeField] private Transform riposo;

    // Posti sul piano dove il cuoco può lasciare un kebab, in metri dal centro del bancone
    private static readonly float[] postiKebab = { 0f, -0.25f, 0.25f, -0.5f, 0.5f, -0.75f, 0.75f };
    private const float FilaKebab = 0.15f;
    private const float MezzoKebab = 0.14f;

    private GestoreGiornata giornata;
    private Portafoglio portafoglio;
    private readonly HashSet<string> assunti = new HashSet<string>();
    private readonly HashSet<string> daPagare = new HashSet<string>(); // Chi ha lavorato oggi, anche se poi licenziato
    private readonly Dictionary<string, Dipendente> alLavoro = new Dictionary<string, Dipendente>();
    private readonly List<Dipendente> inUscita = new List<Dipendente>();

    public IReadOnlyList<Ruolo> Ruoli => ruoli;
    public int QuantiAssunti => assunti.Count;
    public GestoreClienti Clienti { get; private set; }
    public Transform Bancone => bancone;
    public Vector3 PuntoRiposo => riposo.position;

    /// <summary>Direzione dal bancone verso la cucina.</summary>
    public Vector3 LatoCucina => bancone.forward;

    /// <summary>Vero se c'è ancora qualcuno: la porta resta aperta per farlo uscire.</summary>
    public bool CeQualcuno => alLavoro.Count > 0 || inUscita.Exists(d => d != null);

    private void Awake()
    {
        giornata = GetComponent<GestoreGiornata>();
        portafoglio = GetComponent<Portafoglio>();
        Clienti = GetComponent<GestoreClienti>();
    }

    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    public bool Assunto(Ruolo r) => assunti.Contains(r.codice);
    public void Assumi(Ruolo r) => assunti.Add(r.codice);
    public void Licenzia(Ruolo r) => assunti.Remove(r.codice);

    private void Update()
    {
        bool turno = giornata.StatoAttuale != GestoreGiornata.Stato.Chiuso;
        foreach (Ruolo r in ruoli)
        {
            bool serve = turno && assunti.Contains(r.codice);
            bool presente = alLavoro.ContainsKey(r.codice);
            if (serve && !presente) Entra(r);
            else if (!serve && presente) Esce(r);
        }
    }

    private void Entra(Ruolo r)
    {
        Dipendente d = Instantiate(r.prefab, ingresso.position, ingresso.rotation);
        d.name = r.nome;
        d.Inizia(this);
        alLavoro.Add(r.codice, d);
        daPagare.Add(r.codice);
    }

    private void Esce(Ruolo r)
    {
        Dipendente d = alLavoro[r.codice];
        alLavoro.Remove(r.codice);
        if (d == null) return;
        d.Congeda(Clienti.PuntoStradaCasuale());
        inUscita.RemoveAll(x => x == null);
        inUscita.Add(d);
    }

    /// <summary>Chiamato alla chiusura. Restituisce quanto è stato pagato.</summary>
    public int PagaStipendi()
    {
        int totale = 0;
        foreach (Ruolo r in ruoli)
        {
            if (daPagare.Contains(r.codice)) totale += r.stipendio;
        }
        daPagare.Clear();
        portafoglio.Addebita(totale);
        return totale;
    }

    // ---------- Bancone ----------

    /// <summary>Punto sul piano: x lungo il bancone, z verso la cucina, in metri dal centro.</summary>
    public Vector3 PuntoSulBancone(float x, float z)
    {
        return bancone.position + bancone.rotation * new Vector3(x, bancone.lossyScale.y / 2f, z);
    }

    public bool SulBancone(Vector3 punto)
    {
        Vector3 d = Quaternion.Inverse(bancone.rotation) * (punto - bancone.position);
        Vector3 m = bancone.lossyScale / 2f;
        return Mathf.Abs(d.x) <= m.x + 0.05f && Mathf.Abs(d.z) <= m.z + 0.05f && d.y > m.y - 0.2f && d.y < m.y + 0.6f;
    }

    public bool PostoLiberoSulBancone(out Vector3 posto)
    {
        foreach (float x in postiKebab)
        {
            posto = PuntoSulBancone(x, FilaKebab) + Vector3.up * (MezzoKebab + 0.01f);
            if (!Physics.CheckBox(posto, new Vector3(0.06f, MezzoKebab - 0.01f, 0.06f), bancone.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        }
        posto = Vector3.zero;
        return false;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati) => dati.assunti.AddRange(assunti);

    public void Carica(DatiSalvataggio dati)
    {
        foreach (Dipendente d in alLavoro.Values) if (d != null) Destroy(d.gameObject);
        foreach (Dipendente d in inUscita) if (d != null) Destroy(d.gameObject);
        alLavoro.Clear();
        daPagare.Clear();
        inUscita.Clear();
        assunti.Clear();
        assunti.UnionWith(dati.assunti);
    }
}
