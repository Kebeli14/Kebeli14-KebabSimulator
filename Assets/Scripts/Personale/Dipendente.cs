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

    /// <summary>Smette subito e se ne va a casa.</summary>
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

    /// <summary>Pavimento libero da cui raggiungere un oggetto, di preferenza dal lato cucina del bancone.</summary>
    private Vector3 PuntoDiLavoro(Vector3 oggetto)
    {
        Vector3 aTerra = new Vector3(oggetto.x, transform.position.y, oggetto.z);
        if (Locale.SulBancone(oggetto))
        {
            // Dal bordo del bancone, non dalla vaschetta, che può essere più lontana
            Vector3 lato = Locale.LatoCucina;
            Vector3 bordo = aTerra - lato * Vector3.Dot(aTerra - Locale.Bancone.position, lato) + lato * 0.5f;
            foreach (float d in new[] { 0.4f, 0.5f })
            {
                if (NavMesh.SamplePosition(bordo + lato * d, out NavMeshHit h, 0.3f, NavMesh.AllAreas)) return h.position;
            }
        }

        foreach (float d in distanze)
        {
            if (NavMesh.SamplePosition(aTerra - Locale.LatoCucina * d, out NavMeshHit h, 0.3f, NavMesh.AllAreas)) return h.position;
        }
        return NavMesh.SamplePosition(aTerra, out NavMeshHit vicino, 2f, NavMesh.AllAreas) ? vicino.position : transform.position;
    }
}
