using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Un cliente: si mette in fila, ordina quando è il primo, aspetta il kebab e se ne va.
/// La fila è gestita da GestoreClienti.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Cliente : MonoBehaviour, IInteragibile
{
    public enum Stato { InFila, VuoleOrdinare, AspettaKebab, SeNeVa }

    [Tooltip("Secondi di attesa sopportati al bancone. In fila la pazienza cala a metà velocità.")]
    [SerializeField, Min(1f)] private float secondiPazienza = 100f;

    [SerializeField] private Renderer corpo;

    private const float DistanzaArrivo = 0.2f;
    private const float TempoMassimoUscita = 40f;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private NavMeshAgent agente;
    private GestoreClienti gestore;
    private Quaternion direzioneBancone;
    private bool primo;
    private float tempoUscita;

    public Stato StatoAttuale { get; private set; } = Stato.InFila;
    public Ordine Ordine { get; private set; }

    /// <summary>Da 1 (appena arrivato) a 0 (se ne va arrabbiato).</summary>
    public float Pazienza { get; private set; } = 1f;

    private bool Arrivato => !agente.pathPending && agente.remainingDistance <= DistanzaArrivo;

    private void Awake() => agente = GetComponent<NavMeshAgent>();

    public void Prepara(GestoreClienti gestoreClienti, Ordine ordine, Color colore)
    {
        gestore = gestoreClienti;
        Ordine = ordine;

        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, colore);
        corpo.SetPropertyBlock(blocco);
    }

    /// <summary>Assegna il posto in fila. Viene richiamato ogni volta che la fila avanza.</summary>
    public void VaiAlPosto(Vector3 posizione, Quaternion direzione, int posto)
    {
        direzioneBancone = direzione;
        primo = posto == 0;
        agente.avoidancePriority = 30 + posto; // Chi è davanti ha la precedenza
        agente.SetDestination(posizione);
    }

    public void Esci(Vector3 uscita)
    {
        StatoAttuale = Stato.SeNeVa;
        agente.avoidancePriority = 60;
        agente.SetDestination(uscita);
    }

    private void Update()
    {
        if (StatoAttuale == Stato.SeNeVa)
        {
            // Il limite di tempo evita clienti bloccati per sempre
            tempoUscita += Time.deltaTime;
            if (Arrivato || tempoUscita > TempoMassimoUscita) Destroy(gameObject);
            return;
        }

        bool fermo = Arrivato;
        if (fermo)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, direzioneBancone, 240f * Time.deltaTime);
            if (primo && StatoAttuale == Stato.InFila) StatoAttuale = Stato.VuoleOrdinare;
        }

        float velocita = primo && fermo ? 1f : 0.5f;
        Pazienza = Mathf.Max(0f, Pazienza - velocita * Time.deltaTime / secondiPazienza);
        if (Pazienza <= 0f) gestore.PerdiCliente(this, "Un cliente si è stancato di aspettare");
    }

    // ---------- Interazione ----------

    public string Suggerimento(Interazione giocatore)
    {
        if (StatoAttuale == Stato.VuoleOrdinare) return "Prendi l'ordine";

        Kebab kebab = giocatore.KebabInMano;
        if (StatoAttuale == Stato.AspettaKebab && kebab != null && kebab.Incartato) return "Consegna il kebab";

        return null;
    }

    public void Interagisci(Interazione giocatore)
    {
        if (StatoAttuale == Stato.VuoleOrdinare)
        {
            StatoAttuale = Stato.AspettaKebab;
            return;
        }

        Kebab kebab = giocatore.KebabInMano;
        Valutazione valutazione = Ordine.Valuta(kebab.Ingredienti, kebab.CotturaCarne, Pazienza);
        giocatore.OggettoInMano.Elimina();
        gestore.Consegna(this, valutazione);
    }
}
