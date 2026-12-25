using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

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
    private const float MezzoKebab = 0.14f;   // Metà lunghezza
    private const float RaggioKebab = 0.055f;
    private const float DistanzaColleghi = 0.5f;

    // Dove può aspettare chi non ha niente da fare, in metri dal bancone: lato e verso l'ingresso
    private static readonly Vector2[] postiRiposo =
    {
        new Vector2(-2.6f, 1.2f), new Vector2(2.6f, 1.2f), new Vector2(-3.2f, 2.2f), new Vector2(3.2f, 2.2f),
        new Vector2(-2.2f, 3f), new Vector2(2.2f, 3f), new Vector2(-3f, 4.5f), new Vector2(3f, 4.5f)
    };

    [Header("Turni")]
    [Tooltip("Secondi tra l'arrivo di un dipendente e il successivo. Vale metà quando escono.")]
    [SerializeField, Min(0f)] private float secondiTraArrivi = 4f;

    private GestoreGiornata giornata;
    private Portafoglio portafoglio;
    private readonly Dictionary<string, int> assunti = new Dictionary<string, int>(); // Il numero decide che faccia ha
    private float prossimoMovimento;
    private readonly HashSet<string> daPagare = new HashSet<string>(); // Chi ha lavorato oggi, anche se poi licenziato
    private readonly Dictionary<string, Dipendente> alLavoro = new Dictionary<string, Dipendente>();
    private readonly List<Dipendente> inUscita = new List<Dipendente>();

    public IReadOnlyList<Ruolo> Ruoli => ruoli;
    public int QuantiAssunti => assunti.Count;
    public GestoreClienti Clienti { get; private set; }
    public Transform Bancone => bancone;

    /// <summary>Punto davanti al bancone, da guardare quando non si lavora.</summary>
    public Vector3 CentroSala => Vector3.Lerp(bancone.position, ingresso.position, 0.45f);

    /// <summary>Un posto con spazio intorno: i mobili possono cambiare da un giorno all'altro.</summary>
    public Vector3 PuntoRiposo
    {
        get
        {
            foreach (Vector2 p in postiRiposo)
            {
                Vector3 punto = bancone.position + bancone.right * p.x - bancone.forward * p.y;
                punto.y = ingresso.position.y;
                if (!NavMesh.SamplePosition(punto, out NavMeshHit h, 0.3f, NavMesh.AllAreas)) continue;
                if (NavMesh.FindClosestEdge(h.position, out NavMeshHit bordo, NavMesh.AllAreas) && bordo.distance < 0.35f) continue;
                return h.position;
            }
            return riposo.position;
        }
    }

    /// <summary>Chi sta lavorando adesso.</summary>
    public IEnumerable<Dipendente> InScena => alLavoro.Values;

    /// <summary>Vero se in quel punto c'è già un collega.</summary>
    public bool Occupato(Vector3 punto, Dipendente chi)
    {
        foreach (Dipendente d in alLavoro.Values)
        {
            if (d == null || d == chi) continue;
            Vector3 distanza = d.transform.position - punto;
            distanza.y = 0f;
            if (distanza.sqrMagnitude < DistanzaColleghi * DistanzaColleghi) return true;
        }
        return false;
    }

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

    public bool Assunto(Ruolo r) => assunti.ContainsKey(r.codice);
    public void Assumi(Ruolo r) => assunti[r.codice] = Random.Range(1, int.MaxValue);
    public void Licenzia(Ruolo r) => assunti.Remove(r.codice);

    private void Update()
    {
        if (Time.time < prossimoMovimento) return; // Uno alla volta, così non si sovrappongono sulla porta
        bool turno = giornata.StatoAttuale != GestoreGiornata.Stato.Chiuso;
        foreach (Ruolo r in ruoli)
        {
            bool serve = turno && assunti.ContainsKey(r.codice);
            bool presente = alLavoro.ContainsKey(r.codice);
            if (serve == presente) continue;

            if (serve) Entra(r);
            else Esce(r);
            prossimoMovimento = Time.time + (serve ? secondiTraArrivi : secondiTraArrivi / 2f);
            return;
        }
    }

    private void Entra(Ruolo r)
    {
        Dipendente d = Instantiate(r.prefab, ingresso.position, ingresso.rotation);
        d.name = r.nome;
        d.GetComponent<AspettoCliente>().Vesti(assunti[r.codice]);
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
            posto = PuntoSulBancone(x, FilaKebab) + Vector3.up * (RaggioKebab + 0.002f);
            if (!Physics.CheckBox(posto, new Vector3(RaggioKebab, RaggioKebab - 0.005f, MezzoKebab), bancone.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        }
        posto = Vector3.zero;
        return false;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        foreach (KeyValuePair<string, int> a in assunti)
        {
            dati.assunti.Add(a.Key);
            dati.volti.Add(a.Value);
        }
    }

    public void Carica(DatiSalvataggio dati)
    {
        foreach (Dipendente d in alLavoro.Values) if (d != null) Destroy(d.gameObject);
        foreach (Dipendente d in inUscita) if (d != null) Destroy(d.gameObject);
        alLavoro.Clear();
        daPagare.Clear();
        inUscita.Clear();
        assunti.Clear();
        prossimoMovimento = 0f;

        // I salvataggi precedenti non hanno i volti: se ne sceglie uno, che poi resta
        for (int i = 0; i < dati.assunti.Count; i++)
        {
            assunti[dati.assunti[i]] = i < dati.volti.Count ? dati.volti[i] : Random.Range(1, int.MaxValue);
        }
    }
}
