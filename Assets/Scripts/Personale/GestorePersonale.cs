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

    // Posti sul piano dove il cuoco può lasciare ciò che prepara, in metri dal centro del bancone
    private static readonly float[] postiSulPiano = { 0.3f, 0.5f, 0.7f, 0.9f, 0.15f, -0.1f, -0.3f }; // A sinistra prepara il cuoco
    private const float FilaPiano = 0.15f;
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
            if (!alLavoro.TryGetValue(r.codice, out Dipendente d))
            {
                if (!serve) continue;
                Entra(r);
                prossimoMovimento = Time.time + secondiTraArrivi;
                return;
            }

            // Chi ha finito il turno esce comunque: se serve ancora, poi rientra
            if (serve && d != null && !d.TurnoFinito) continue;
            if (d != null)
            {
                d.FineTurno();
                if (!d.PuoAndare) continue;
            }
            Esce(r);
            prossimoMovimento = Time.time + secondiTraArrivi / 2f;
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
        foreach (Dipendente d in alLavoro.Values) if (d != null) d.FineTurno(); // Subito, così posano tutto prima di un salvataggio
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

    /// <summary>Primo posto in cui ci sta l'oggetto, alla sua altezza giusta.</summary>
    public bool PostoLiberoSulBancone(OggettoRaccoglibile oggetto, out Vector3 posto)
    {
        Vector3 mezza = oggetto.MezzaMisuraDaPosato;
        foreach (float x in postiSulPiano)
        {
            posto = PuntoSulBancone(x, FilaPiano) + Vector3.up * (mezza.y + 0.002f);
            if (!Physics.CheckBox(posto, mezza - Vector3.up * Mathf.Min(0.005f, mezza.y / 2f), bancone.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        }
        posto = Vector3.zero;
        return false;
    }

    // ---------- Scatole ----------

    // Pile accanto al bancone, in metri dal suo bordo: di lato e verso la cucina
    private static readonly Vector2[] pile = { new Vector2(0.4f, 0.2f), new Vector2(0.4f, -0.25f), new Vector2(0.95f, 0.2f), new Vector2(0.95f, -0.25f) };
    private static readonly Vector3 mezzaScatola = new Vector3(0.24f, 0.165f, 0.19f);
    private const float AltezzaScatola = 0.35f;
    private const int StratiScatole = 3;

    private readonly Dictionary<Dipendente, Scatola> prenotate = new Dictionary<Dipendente, Scatola>();

    /// <summary>Vero se c'è qualcuno che può portare dentro le consegne al posto del cuoco.</summary>
    public bool QualcunoPortaScatole => assunti.ContainsKey("cassiere") || assunti.ContainsKey("pulizie");

    public void Prenota(Scatola s, Dipendente chi) => prenotate[chi] = s;
    public void Libera(Dipendente chi) => prenotate.Remove(chi);

    /// <summary>Vero se è piena, a terra e nessun altro se ne sta occupando.</summary>
    public bool Disponibile(Scatola s, Dipendente chi)
    {
        if (s == null || s.Vuota || !s.isActiveAndEnabled) return false;
        if (!s.TryGetComponent(out OggettoRaccoglibile o) || !o.enabled || o.InMano) return false;
        foreach (KeyValuePair<Dipendente, Scatola> p in prenotate)
        {
            if (p.Key != chi && p.Value == s) return false;
        }
        return true;
    }

    /// <summary>Una scatola rimasta fuori dalla porta, partendo da quelle in cima, oppure null.</summary>
    public Scatola ScatolaDaPortare(Dipendente chi)
    {
        Scatola scelta = null;
        foreach (IScorta x in Magazzino.Tutte)
        {
            if (!(x is Scatola s) || !Disponibile(s, chi) || AreaArredabile.Contiene(s.transform.position)) continue;
            if (scelta == null || s.transform.position.y > scelta.transform.position.y + 0.05f) scelta = s;
        }
        return scelta != null && PostoPerScatola(out _) ? scelta : null;
    }

    /// <summary>Primo posto libero nelle pile accanto al bancone, prima a sinistra e poi a destra.</summary>
    public bool PostoPerScatola(out Vector3 posto)
    {
        float terra = ingresso.position.y;
        foreach (float lato in new[] { -1f, 1f })
        {
            for (int strato = 0; strato < StratiScatole; strato++)
            {
                foreach (Vector2 p in pile)
                {
                    float x = lato * (bancone.lossyScale.x / 2f + p.x);
                    posto = bancone.position + bancone.right * x + bancone.forward * p.y;
                    posto.y = terra + 0.02f + AltezzaScatola * (strato + 0.5f) + 0.005f * strato;
                    if (!AreaArredabile.Contiene(posto)) continue;
                    if (Physics.CheckBox(posto, mezzaScatola, bancone.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

                    // Dal secondo strato in su, solo sopra un'altra scatola
                    if (strato > 0 && !(Physics.Raycast(posto, Vector3.down, out RaycastHit h, AltezzaScatola, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && h.collider.GetComponentInParent<Scatola>() != null)) continue;
                    return true;
                }
            }
        }
        posto = Vector3.zero;
        return false;
    }

    private OggettoRaccoglibile assegnato;
    private Cliente destinatario;

    /// <summary>Il cuoco dice per chi è il kebab: il cassiere lo consegna anche se manca un ingrediente finito.</summary>
    public void Assegna(OggettoRaccoglibile kebab, Cliente cliente)
    {
        assegnato = kebab;
        destinatario = cliente;
    }

    public bool EPer(OggettoRaccoglibile kebab, Cliente cliente) => kebab != null && kebab == assegnato && cliente == destinatario;

    /// <summary>Vero se quel piatto è già sul bancone o in mano al giocatore, pronto da consegnare.</summary>
    public bool GiaPronto(Piatto piatto)
    {
        foreach (OggettoRaccoglibile o in OggettoRaccoglibile.Tutti)
        {
            if (!o.TryGetComponent(out Pietanza p) || p.Piatto != piatto || !p.Pronta || p.Bruciata) continue;
            if (o.InMano || SulBancone(o.transform.position)) return true;
        }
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
        prenotate.Clear();
        assunti.Clear();
        prossimoMovimento = 0f;

        // I salvataggi precedenti non hanno i volti: se ne sceglie uno, che poi resta
        for (int i = 0; i < dati.assunti.Count; i++)
        {
            assunti[dati.assunti[i]] = i < dati.volti.Count ? dati.volti[i] : Random.Range(1, int.MaxValue);
        }
    }
}
