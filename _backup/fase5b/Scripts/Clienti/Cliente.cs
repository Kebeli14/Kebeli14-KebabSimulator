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

    [Header("Pazienza")]
    [Tooltip("Secondi di attesa sopportati al bancone prima di andarsene.")]
    [SerializeField, Min(1f)] private float secondiPazienza = 300f;

    [Tooltip("Quanto cala la pazienza mentre è in fila (0,25 = quattro volte più lentamente).")]
    [SerializeField, Range(0f, 1f)] private float caloInFila = 0.25f;

    [Tooltip("Pazienza recuperata quando il giocatore prende l'ordine.")]
    [SerializeField, Range(0f, 1f)] private float recuperoOrdine = 0.3f;

    private const float DistanzaArrivo = 0.2f;
    private const float TempoMassimoUscita = 40f;

    private NavMeshAgent agente;
    private GestoreClienti gestore;
    private Quaternion direzioneBancone;
    private float timbro; // Ogni cliente ha la sua voce: più grave o più acuta
    private bool primo;
    private float tempoUscita;

    public Stato StatoAttuale { get; private set; } = Stato.InFila;
    public Ordine Ordine { get; private set; }

    /// <summary>Da 1 (appena arrivato) a 0 (se ne va arrabbiato).</summary>
    public float Pazienza { get; private set; } = 1f;

    /// <summary>Vero da quando ha raggiunto la fila: prima sta ancora camminando dalla strada.</summary>
    public bool EInCoda { get; private set; }

    private bool Arrivato => !agente.pathPending && agente.remainingDistance <= DistanzaArrivo;

    /// <summary>Lo imposta la porta quando il cliente la attraversa, per suonare il campanello una volta sola.</summary>
    public bool EntratoNelLocale { get; set; }

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        timbro = Random.Range(0.85f, 1.5f);
    }

    public void Parla(Suono frase) => GestoreSuoni.Riproduci(frase, transform.position + Vector3.up * 1.6f, timbro);

    public void Prepara(GestoreClienti gestoreClienti, Ordine ordine)
    {
        gestore = gestoreClienti;
        Ordine = ordine;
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
            EInCoda = true;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, direzioneBancone, 240f * Time.deltaTime);
            if (primo && StatoAttuale == Stato.InFila) StatoAttuale = Stato.VuoleOrdinare;
        }

        // Mentre arriva dalla strada non perde pazienza
        if (!EInCoda) return;

        float velocita = primo ? 1f : caloInFila;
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
            Pazienza = Mathf.Min(1f, Pazienza + recuperoOrdine);
            Parla(Suono.VoceOrdina);
            return;
        }

        Kebab kebab = giocatore.KebabInMano;
        Valutazione valutazione = Ordine.Valuta(kebab.Ingredienti, kebab.CotturaCarne, Pazienza);
        giocatore.OggettoInMano.Elimina();
        gestore.Consegna(this, valutazione);
    }
}
