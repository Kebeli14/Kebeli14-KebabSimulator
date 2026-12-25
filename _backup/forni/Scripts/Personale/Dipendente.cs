using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Base di chi lavora nel locale: sa camminare, girarsi e tornare a casa.
/// Ogni ruolo descrive il suo lavoro nella coroutine Lavora.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(AnimazioneCliente))]
public abstract class Dipendente : MonoBehaviour
{
    private const float DistanzaArrivo = 0.15f;
    private const float AttesaMassima = 15f;
    private const float TempoMassimoUscita = 60f;

    // Prova il pavimento dal lato cucina a queste distanze dalla postazione
    private static readonly float[] distanze = { 0.85f, 1f, 0.7f };

    // Se il posto è occupato da un collega si mette un po' più in là
    private static readonly float[] spostamenti = { 0f, -0.35f, 0.35f, -0.6f, 0.6f };

    private NavMeshAgent agente;

    protected AnimazioneCliente Animazione { get; private set; }
    protected GestorePersonale Locale { get; private set; }

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        Animazione = GetComponent<AnimazioneCliente>();
        agente.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; // In cucina c'è poco spazio: non devono bloccarsi a vicenda
    }

    public void Inizia(GestorePersonale gestore)
    {
        Locale = gestore;
        StartCoroutine(Lavora());
    }

    protected abstract IEnumerator Lavora();

    /// <summary>Per posare ciò che ha in mano.</summary>
    protected virtual void PrimaDiUscire()
    {
    }

    /// <summary>Cosa fa dopo la chiusura, prima di andare a casa.</summary>
    protected virtual IEnumerator UltimiLavori()
    {
        yield break;
    }

    public bool TurnoFinito { get; private set; }

    /// <summary>Vero quando ha finito anche gli ultimi lavori.</summary>
    public bool PuoAndare { get; private set; }

    /// <summary>Smette di lavorare e posa ciò che ha in mano.</summary>
    public void FineTurno()
    {
        if (TurnoFinito) return;
        TurnoFinito = true;
        StopAllCoroutines();
        PrimaDiUscire();
        StartCoroutine(Chiude());
    }

    private IEnumerator Chiude()
    {
        yield return UltimiLavori();
        PuoAndare = true;
    }

    /// <summary>Se ne va a casa.</summary>
    public void Congeda(Vector3 uscita)
    {
        StopAllCoroutines();
        StartCoroutine(VaiACasa(uscita));
    }

    private IEnumerator VaiACasa(Vector3 uscita)
    {
        agente.SetDestination(uscita);
        yield return null;
        for (float t = 0f; t < TempoMassimoUscita && InViaggio; t += Time.deltaTime) yield return null;
        Destroy(gameObject);
    }

    private bool InViaggio => agente.pathPending || agente.remainingDistance > DistanzaArrivo;

    protected IEnumerator Vai(Vector3 punto)
    {
        agente.SetDestination(punto);
        yield return null;
        for (float t = 0f; t < AttesaMassima && InViaggio; t += Time.deltaTime) yield return null;
    }

    protected IEnumerator Guarda(Vector3 punto)
    {
        Vector3 direzione = punto - transform.position;
        direzione.y = 0f;
        if (direzione.sqrMagnitude < 0.01f) yield break;

        Quaternion fine = Quaternion.LookRotation(direzione);
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, fine, 540f * Time.deltaTime);
            yield return null;
        }
    }

    protected IEnumerator VaiEGuarda(Vector3 oggetto)
    {
        yield return Vai(PuntoDiLavoro(oggetto));
        yield return Guarda(oggetto);
    }

    /// <summary>Si avvicina a un oggetto qualsiasi, dal lato più comodo, e lo guarda.</summary>
    protected IEnumerator VaiAccanto(Vector3 oggetto, float distanza)
    {
        Vector3 aTerra = new Vector3(oggetto.x, transform.position.y, oggetto.z);
        Vector3 scelto = PuntoDiLavoro(oggetto);
        float migliore = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 prova = aTerra + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * distanza;
            if (!NavMesh.SamplePosition(prova, out NavMeshHit h, 0.25f, NavMesh.AllAreas) || !AreaArredabile.Contiene(h.position)) continue;

            // Meglio vicino a dove si trova già, ma non schiacciato contro un muro
            float spazio = NavMesh.FindClosestEdge(h.position, out NavMeshHit bordo, NavMesh.AllAreas) ? Mathf.Min(bordo.distance, 0.5f) : 0.5f;
            float voto = Vector3.Distance(transform.position, h.position) - spazio * 3f;
            if (voto >= migliore) continue;
            migliore = voto;
            scelto = h.position;
        }
        yield return Vai(scelto);
        yield return Guarda(oggetto);
    }

    /// <summary>Pavimento libero da cui raggiungere un oggetto, di preferenza dal lato cucina del bancone.</summary>
    private Vector3 PuntoDiLavoro(Vector3 oggetto)
    {
        Vector3 aTerra = new Vector3(oggetto.x, transform.position.y, oggetto.z);
        if (Locale.SulBancone(oggetto))
        {
            // Dal bordo del bancone, non dalla vaschetta, che può essere più lontana
            Vector3 lato = Locale.LatoCucina;
            Vector3 bordo = aTerra - lato * Vector3.Dot(aTerra - Locale.Bancone.position, lato) + lato * 0.5f;
            foreach (float s in spostamenti)
            {
                if (NavMesh.SamplePosition(bordo + lato * 0.45f + Locale.Bancone.right * s, out NavMeshHit h, 0.3f, NavMesh.AllAreas)
                    && !Locale.Occupato(h.position, this)) return h.position;
            }
        }

        foreach (float d in distanze)
        {
            if (NavMesh.SamplePosition(aTerra - Locale.LatoCucina * d, out NavMeshHit h, 0.3f, NavMesh.AllAreas)) return h.position;
        }
        return NavMesh.SamplePosition(aTerra, out NavMeshHit vicino, 2f, NavMesh.AllAreas) ? vicino.position : transform.position;
    }
}
