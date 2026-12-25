using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Un cliente: si mette in fila, ordina quando è il primo, aspetta il kebab
/// e poi se ne va oppure si siede a mangiarlo.
/// La fila è gestita da GestoreClienti.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Cliente : MonoBehaviour, IInteragibile
{
    public enum Stato { InFila, VuoleOrdinare, AspettaKebab, SeNeVa, VaAlPosto, Seduto, Passante }

    [Header("Pazienza")]
    [Tooltip("Secondi di attesa sopportati al bancone prima di andarsene.")]
    [SerializeField, Min(1f)] private float secondiPazienza = 300f;

    [Tooltip("Quanto cala la pazienza mentre è in fila (0,25 = quattro volte più lentamente).")]
    [SerializeField, Range(0f, 1f)] private float caloInFila = 0.25f;

    [Tooltip("Pazienza recuperata quando il giocatore prende l'ordine.")]
    [SerializeField, Range(0f, 1f)] private float recuperoOrdine = 0.3f;

    [Header("A tavola")]
    [SerializeField] private float secondiMinimiPasto = 25f;
    [SerializeField] private float secondiMassimiPasto = 40f;

    // Come sta il kebab nella mano, rispetto all'avambraccio
    private static readonly Vector3 posizioneKebab = new Vector3(-0.005f, -0.31f, 0.06f);
    private static readonly Quaternion rotazioneKebab = Quaternion.Euler(90f, 0f, 0f);

    private const float TempoMassimoPosto = 25f;
    private const float DistanzaArrivo = 0.2f;
    private const float TempoMassimoUscita = 60f;
    private const float TempoMassimoPasseggiata = 90f;
    private const float VelocitaCliente = 1.7f;

    private NavMeshAgent agente;
    private AnimazioneCliente animazione;
    private GameObject kebabInMano;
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

    /// <summary>Passante sul marciapiede davanti al locale: può decidere di entrare.</summary>
    public bool VicinoAlLocale { get; private set; }

    private bool Arrivato => agente.isOnNavMesh && !agente.pathPending && agente.remainingDistance <= DistanzaArrivo;

    /// <summary>Lo imposta la porta quando il cliente la attraversa, per suonare il campanello una volta sola.</summary>
    public bool EntratoNelLocale { get; set; }

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        animazione = GetComponent<AnimazioneCliente>();
        timbro = Random.Range(0.85f, 1.5f);
    }

    public void Parla(Suono frase) => GestoreSuoni.Riproduci(frase, transform.position + Vector3.up * 1.6f, timbro);

    /// <summary>Cammina lungo la strada fino a sparire dall'altra parte.</summary>
    public void Passeggia(Vector3 meta, bool vicino)
    {
        StatoAttuale = Stato.Passante;
        VicinoAlLocale = vicino;
        agente.speed = Random.Range(1.2f, 1.9f);
        agente.avoidancePriority = Random.Range(60, 90);
        agente.SetDestination(meta);
    }

    /// <summary>Da qui in poi è un cliente, anche se un attimo prima stava solo passando.</summary>
    public void Prepara(GestoreClienti gestoreClienti, Ordine ordine)
    {
        gestore = gestoreClienti;
        Ordine = ordine;
        StatoAttuale = Stato.InFila;
        agente.speed = VelocitaCliente;
        tempoUscita = 0f;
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

    // ---------- Mangiare al tavolo ----------

    /// <summary>accesso è il punto calpestabile più vicino al posto, da cui si siede e si rialza.</summary>
    public void VaiASederti(PostoASedere posto, Vector3 accesso)
    {
        StatoAttuale = Stato.VaAlPosto;
        posto.Occupa(this);
        agente.avoidancePriority = 50;
        agente.SetDestination(accesso);
        StartCoroutine(MangiaAlTavolo(posto, accesso));
    }

    private IEnumerator MangiaAlTavolo(PostoASedere posto, Vector3 accesso)
    {
        float attesa = 0f;
        while (!Arrivato && attesa < TempoMassimoPosto)
        {
            attesa += Time.deltaTime;
            yield return null;
        }

        if (!Arrivato)
        {
            // Non riesce ad arrivarci: porta via il kebab
            posto.Libera();
            Esci(gestore.PuntoStradaCasuale());
            yield break;
        }

        // Da qui si muove senza NavMesh, perché la sedia non è calpestabile
        StatoAttuale = Stato.Seduto;
        agente.enabled = false;
        animazione.Seduto = true;
        Vector3 sedile = posto.transform.position;
        sedile.y = animazione.AltezzaDaSeduto(sedile.y);
        yield return Scivola(sedile, posto.transform.rotation, 0.7f);

        animazione.Mangia = true;
        yield return new WaitForSeconds(Random.Range(secondiMinimiPasto, secondiMassimiPasto));
        animazione.Mangia = false;
        animazione.ConKebab = false;
        if (kebabInMano != null) Destroy(kebabInMano);
        gestore.FinePasto(this, posto);

        animazione.Seduto = false;
        yield return Scivola(accesso, transform.rotation, 0.7f);
        posto.Libera();
        agente.enabled = true;
        Esci(gestore.PuntoStradaCasuale());
    }

    private IEnumerator Scivola(Vector3 fine, Quaternion rotazioneFinale, float durata)
    {
        Vector3 inizio = transform.position;
        Quaternion rotazioneIniziale = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / durata)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(inizio, fine, k), Quaternion.Slerp(rotazioneIniziale, rotazioneFinale, k));
            yield return null;
        }
        transform.SetPositionAndRotation(fine, rotazioneFinale);
    }

    private void Update()
    {
        // In questi due stati comanda MangiaAlTavolo
        if (StatoAttuale == Stato.VaAlPosto || StatoAttuale == Stato.Seduto) return;

        if (StatoAttuale == Stato.Passante)
        {
            tempoUscita += Time.deltaTime;
            if (Arrivato || tempoUscita > TempoMassimoPasseggiata) Destroy(gameObject);
            return;
        }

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
            PrendiOrdine();
            return;
        }

        Ricevi(giocatore.OggettoInMano);
    }

    /// <summary>Usato dal giocatore e dal cassiere.</summary>
    public void PrendiOrdine()
    {
        if (StatoAttuale != Stato.VuoleOrdinare) return;
        StatoAttuale = Stato.AspettaKebab;
        Pazienza = Mathf.Min(1f, Pazienza + recuperoOrdine);
        Parla(Suono.VoceOrdina);
    }

    /// <summary>Assaggia, decide se accettarlo e in quel caso se lo prende in mano.</summary>
    public void Ricevi(OggettoRaccoglibile oggetto)
    {
        Kebab kebab = oggetto.GetComponent<Kebab>();
        Valutazione valutazione = Ordine.Valuta(kebab.Ingredienti, kebab.CotturaCarne, Pazienza);

        if (valutazione.rifiutato)
        {
            oggetto.Elimina();
        }
        else
        {
            kebabInMano = kebab.gameObject;
            oggetto.CediA(animazione.Mano, posizioneKebab, rotazioneKebab);
            animazione.ConKebab = true;
        }

        gestore.Consegna(this, valutazione);
    }
}
