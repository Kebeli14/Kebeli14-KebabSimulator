using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>Fa arrivare i clienti dalla strada, tiene in ordine la fila e registra le consegne.</summary>
public class GestoreClienti : MonoBehaviour
{
    [Header("Collegamenti")]
    [SerializeField] private Cliente prefabCliente;
    [SerializeField] private Catalogo catalogo;

    [Tooltip("Dove sta il primo della fila. La freccia blu deve guardare il bancone.")]
    [SerializeField] private Transform puntoBancone;

    [Tooltip("Punti della strada da cui i clienti arrivano e dove tornano.")]
    [SerializeField] private Transform[] puntiStrada;

    [Header("Fila")]
    [SerializeField, Min(1)] private int postiInFila = 5;
    [SerializeField] private float distanzaInFila = 0.9f;

    [Header("Arrivi (secondi tra un cliente e l'altro)")]
    [SerializeField] private float intervalloNormale = 35f;
    [SerializeField] private float intervalloPunta = 20f;

    [Header("Ordini")]
    [SerializeField, Range(0f, 1f)] private float probabilitaDoppiaCarne = 0.15f;

    [Header("Passanti")]
    [SerializeField, Min(0)] private int passantiMassimi = 7;
    [SerializeField] private float intervalloPassanti = 5f;

    [Tooltip("I due capi del marciapiede di fronte: chi passa lì non entra.")]
    [SerializeField] private Transform[] stradaLontana;

    [Header("Mangiare al tavolo")]
    [Tooltip("Probabilità che un cliente servito cerchi un posto libero.")]
    [SerializeField, Range(0f, 1f)] private float probabilitaSedersi = 0.65f;

    [Tooltip("Mancia in centesimi di chi mangia seduto, con arredamento 100 su 100.")]
    [SerializeField, Min(0)] private int manciaArredamento = 200;

    [Tooltip("Lasciata sul tavolo: finché non la butti, quel posto non viene usato.")]
    [SerializeField] private OggettoRaccoglibile prefabCartaccia;

    private readonly List<Cliente> fila = new List<Cliente>();
    private readonly List<Cliente> tutti = new List<Cliente>();
    private readonly List<Cliente> passanti = new List<Cliente>(); // Non contano come clienti
    private Listino listino;
    private float prossimoPassante;
    private float prossimoArrivo;

    public event Action<Valutazione> ClienteServito;
    public event Action ClientePerso;

    /// <summary>Mancia in più lasciata da chi ha mangiato seduto, in centesimi.</summary>
    public event Action<int> ManciaAlTavolo;

    public bool FilaVuota => fila.Count == 0;

    /// <summary>Clienti già arrivati in fila, senza contare chi sta ancora camminando.</summary>
    public int InFila
    {
        get
        {
            int quanti = 0;
            foreach (Cliente c in fila)
            {
                if (c.EInCoda) quanti++;
            }
            return quanti;
        }
    }

    /// <summary>Tutti i clienti in scena. Alcuni possono essere già stati distrutti (null).</summary>
    public IReadOnlyList<Cliente> InScena => tutti;

    /// <summary>Lo imposta la reputazione: sotto 1 i clienti arrivano più spesso.</summary>
    public float MoltiplicatoreAttesa { get; set; } = 1f;

    /// <summary>Vero se qualcuno sta mangiando o sta andando a sedersi.</summary>
    public bool QualcunoATavola => tutti.Exists(c => c != null
        && (c.StatoAttuale == Cliente.Stato.VaAlPosto || c.StatoAttuale == Cliente.Stato.Seduto));

    /// <summary>Vero se c'è almeno un cliente in scena, compresi quelli che stanno uscendo.</summary>
    public bool CiSonoClienti => tutti.Exists(c => c != null);

    public Cliente PrimoDellaFila => fila.Count > 0 ? fila[0] : null;

    /// <summary>Il primo cliente arriva poco dopo l'apertura.</summary>
    public void IniziaGiornata() => prossimoArrivo = 3f;

    /// <summary>Chiamato a ogni frame mentre il locale è aperto.</summary>
    public void FaiEntrare(bool oraDiPunta)
    {
        prossimoArrivo -= Time.deltaTime;
        if (prossimoArrivo > 0f) return;

        // Un po' di variazione, così gli arrivi non sembrano a orologio
        prossimoArrivo = (oraDiPunta ? intervalloPunta : intervalloNormale) * MoltiplicatoreAttesa * listino.MoltiplicatoreAttesa * Random.Range(0.7f, 1.3f);
        if (fila.Count < postiInFila) CreaCliente();
    }

    // ---------- Passanti ----------

    private void Awake() => listino = GetComponent<Listino>();

    private void Start()
    {
        // La strada è già viva quando inizia la partita
        for (int i = 0; i < passantiMassimi - 2; i++) CreaPassante(Random.value < 0.6f, Random.Range(0.1f, 0.9f));
    }

    private void Update()
    {
        prossimoPassante -= Time.deltaTime;
        if (prossimoPassante > 0f) return;
        prossimoPassante = intervalloPassanti * Random.Range(0.5f, 1.5f);

        passanti.RemoveAll(p => p == null);
        if (passanti.Count < passantiMassimi) CreaPassante(Random.value < 0.65f, 0f);
    }

    /// <summary>quota è il punto di partenza lungo il marciapiede: 0 all'inizio, 1 alla fine.</summary>
    private Cliente CreaPassante(bool vicino, float quota)
    {
        if (stradaLontana == null || stradaLontana.Length < 2) vicino = true;
        Transform[] capi = vicino ? puntiStrada : stradaLontana;
        int da = Random.Range(0, 2);
        Vector3 scarto = Vector3.forward * Random.Range(-0.7f, 0.7f); // Non tutti sulla stessa riga
        Vector3 partenza = Vector3.Lerp(capi[da].position, capi[1 - da].position, quota) + scarto;

        if (!NavMesh.SamplePosition(partenza, out NavMeshHit punto, 2f, NavMesh.AllAreas))
        {
            Debug.LogError("GestoreClienti: il punto di arrivo non è sul pavimento calpestabile.", this);
            return null;
        }

        Vector3 meta = capi[1 - da].position + scarto;
        Cliente nuovo = Instantiate(prefabCliente, punto.position, Quaternion.LookRotation(meta - partenza));
        nuovo.name = "Cliente";
        nuovo.Passeggia(meta, vicino);
        passanti.Add(nuovo);
        return nuovo;
    }

    /// <summary>Chi, tra i passanti di qua dalla strada, è più vicino all'ingresso.</summary>
    private Cliente PassanteCheEntra()
    {
        const float distanzaMassima = 20f;
        float ingresso = (puntiStrada[0].position.x + puntiStrada[1].position.x) / 2f;
        Cliente scelto = null;
        float migliore = distanzaMassima;

        foreach (Cliente p in passanti)
        {
            if (p == null || !p.VicinoAlLocale) continue;
            float d = Mathf.Abs(p.transform.position.x - ingresso);
            if (d >= migliore) continue;
            migliore = d;
            scelto = p;
        }
        return scelto;
    }

    private void CreaCliente()
    {
        Cliente cliente = PassanteCheEntra();
        if (cliente == null) cliente = CreaPassante(true, 0f);
        if (cliente == null) return;

        passanti.Remove(cliente);
        cliente.Prepara(this);

        tutti.RemoveAll(c => c == null); // Toglie chi è già uscito
        tutti.Add(cliente);
        fila.Add(cliente);
        AggiornaFila();
    }

    /// <summary>Un ordine tra ciò che il locale può preparare adesso.</summary>
    public Ordine NuovoOrdine() => listino.NuovoOrdine(IngredientiCasuali());

    public bool Esaurito(Piatto p) => listino.Esaurito(p);

    private List<Ingrediente> IngredientiCasuali()
    {
        List<Ingrediente> scelti = new List<Ingrediente>();
        List<Ingrediente> contorni = new List<Ingrediente>();

        foreach (Ingrediente i in catalogo.ingredienti)
        {
            if (!i.usaCottura)
            {
                contorni.Add(i);
                continue;
            }

            scelti.Add(i);
            if (Random.value < probabilitaDoppiaCarne) scelti.Add(i);
        }

        // Da uno a quattro contorni diversi
        int quanti = Mathf.Min(Random.Range(1, 5), contorni.Count);
        for (int n = 0; n < quanti; n++)
        {
            int indice = Random.Range(0, contorni.Count);
            scelti.Add(contorni[indice]);
            contorni.RemoveAt(indice);
        }

        return scelti;
    }

    private void AggiornaFila()
    {
        for (int i = 0; i < fila.Count; i++)
        {
            fila[i].VaiAlPosto(Posto(i), puntoBancone.rotation, i);
        }
    }

    private Vector3 Posto(int indice) => puntoBancone.position - puntoBancone.forward * (distanzaInFila * indice);

    /// <summary>Vero se dalla strada si raggiungono tutti i posti della fila.</summary>
    public bool PercorsoLibero()
    {
        NavMeshPath percorso = new NavMeshPath();
        foreach (Transform strada in puntiStrada)
        {
            if (!NavMesh.SamplePosition(strada.position, out NavMeshHit partenza, 2f, NavMesh.AllAreas)) return false;

            for (int i = 0; i < postiInFila; i++)
            {
                if (!NavMesh.SamplePosition(Posto(i), out NavMeshHit arrivo, 0.3f, NavMesh.AllAreas)) return false;
                if (!NavMesh.CalculatePath(partenza.position, arrivo.position, NavMesh.AllAreas, percorso)) return false;
                if (percorso.status != NavMeshPathStatus.PathComplete) return false;
            }
        }
        return true;
    }

    public Vector3 PuntoStradaCasuale() => puntiStrada[Random.Range(0, puntiStrada.Length)].position;

    // ---------- Uscite ----------

    public void Consegna(Cliente cliente, Valutazione v)
    {
        if (v.rifiutato)
        {
            PerdiCliente(cliente, "Il cliente ha rifiutato il kebab");
            return;
        }

        string testo = v.punteggio >= 0.95f ? "Perfetto! " : v.punteggio >= 0.7f ? "Buono. " : "Mah... ";
        testo += "+" + Euro.Formatta(v.pagamento);
        if (v.mancia > 0) testo += " (mancia " + Euro.Formatta(v.mancia) + ")";
        Notifiche.Mostra(testo);
        cliente.Parla(Suono.VoceFelice);
        GestoreSuoni.Riproduci(Suono.Cassa);
        if (v.mancia > 0) GestoreSuoni.Riproduci(Suono.Monete);

        fila.Remove(cliente);
        if (Random.value < probabilitaSedersi && TrovaPosto(cliente, out PostoASedere posto, out Vector3 accesso))
        {
            cliente.VaiASederti(posto, accesso);
        }
        else
        {
            cliente.Esci(PuntoStradaCasuale());
        }
        AggiornaFila();
        ClienteServito?.Invoke(v);
    }

    /// <summary>Sceglie a caso tra i posti liberi, puliti e raggiungibili.</summary>
    private static bool TrovaPosto(Cliente cliente, out PostoASedere scelto, out Vector3 accesso)
    {
        List<PostoASedere> candidati = new List<PostoASedere>(PostoASedere.Tutti);
        NavMeshPath percorso = new NavMeshPath();

        while (candidati.Count > 0)
        {
            int indice = Random.Range(0, candidati.Count);
            scelto = candidati[indice];
            candidati.RemoveAt(indice);
            if (!scelto.Disponibile()) continue;

            // La sedia non è calpestabile: si cerca il pavimento libero più vicino
            Vector3 aTerra = new Vector3(scelto.transform.position.x, cliente.transform.position.y, scelto.transform.position.z);
            if (!NavMesh.SamplePosition(aTerra, out NavMeshHit vicino, 1.1f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(cliente.transform.position, vicino.position, NavMesh.AllAreas, percorso)) continue;
            if (percorso.status != NavMeshPathStatus.PathComplete) continue;

            accesso = vicino.position;
            return true;
        }

        scelto = null;
        accesso = Vector3.zero;
        return false;
    }

    /// <summary>Chiamato dal cliente quando ha finito: mancia per l'arredamento e cartaccia sul tavolo.</summary>
    public void FinePasto(Cliente cliente, PostoASedere posto)
    {
        // Un locale bello ma sporco non convince nessuno
        float gradimento = Arredamento.Punteggio() / (float)Arredamento.Massimo * Pulizia.Punteggio() / Pulizia.Massimo;
        int mancia = Mathf.RoundToInt(manciaArredamento * gradimento / 10f) * 10;
        if (mancia > 0)
        {
            GestoreSuoni.Riproduci(Suono.Monete, posto.transform.position);
            Notifiche.Mostra("Bel locale! Mancia +" + Euro.Formatta(mancia));
            ManciaAlTavolo?.Invoke(mancia);
        }

        if (prefabCartaccia != null && posto.ServeTavolo && posto.TrovaTavolo(out Vector3 piatto, out _))
        {
            OggettoRaccoglibile cartaccia = Instantiate(prefabCartaccia, piatto + Vector3.up * 0.05f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            cartaccia.name = prefabCartaccia.name;
            GestoreSuoni.Riproduci(Suono.Carta, piatto, 1.2f, 0.5f);
        }
    }

    public void PerdiCliente(Cliente cliente, string motivo)
    {
        Notifiche.Mostra(motivo);
        cliente.Parla(Suono.VoceArrabbiata);
        MandaVia(cliente);
        ClientePerso?.Invoke();
    }

    private void MandaVia(Cliente cliente)
    {
        fila.Remove(cliente);
        cliente.Esci(PuntoStradaCasuale());
        AggiornaFila();
    }

    /// <summary>Elimina subito tutti i clienti (usato dal caricamento).</summary>
    public void RimuoviTutti()
    {
        foreach (Cliente c in tutti)
        {
            if (c != null) Destroy(c.gameObject);
        }
        tutti.Clear();
        fila.Clear();
    }
}
