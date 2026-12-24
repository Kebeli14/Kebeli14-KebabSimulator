using UnityEngine;

/// <summary>
/// Orologio del locale: apertura, ore di punta, chiusura e riepilogo.
/// Dopo l'orario di chiusura non entra più nessuno, ma chi è in fila va servito.
/// </summary>
[RequireComponent(typeof(GestoreClienti), typeof(Portafoglio))]
public class GestoreGiornata : MonoBehaviour, ISalvabile
{
    public enum Stato { Chiuso, Aperto, InChiusura }

    [Header("Orari")]
    [SerializeField] private float oraApertura = 11f;
    [SerializeField] private float oraChiusura = 23f;

    [Tooltip("Durata reale della giornata, in secondi.")]
    [SerializeField, Min(10f)] private float durataGiornata = 360f;

    [Header("Inizio")]
    [Tooltip("Spento: una partita nuova parte dal Giorno 1 con il locale già a posto. Comodo per fare prove.")]
    [SerializeField] private bool iniziaDalGiornoZero = true;

    private GestoreClienti clienti;
    private Portafoglio portafoglio;
    private GestorePersonale personale;
    private RiepilogoGiornata inCorso = new RiepilogoGiornata();

    public Stato StatoAttuale { get; private set; } = Stato.Chiuso;

    /// <summary>0 = ristrutturazione, prima della prima apertura.</summary>
    public int Giorno { get; private set; } = 1;
    public float Ora { get; private set; }

    /// <summary>Pranzo e cena: i clienti arrivano più spesso.</summary>
    public bool OraDiPunta => (Ora >= 12f && Ora < 14f) || (Ora >= 19f && Ora < 21f);

    /// <summary>Riepilogo da mostrare a fine giornata, oppure null.</summary>
    public RiepilogoGiornata UltimoRiepilogo { get; private set; }

    private void Awake()
    {
        clienti = GetComponent<GestoreClienti>();
        portafoglio = GetComponent<Portafoglio>();
        personale = GetComponent<GestorePersonale>();
        Ora = oraApertura;
        Giorno = iniziaDalGiornoZero ? 0 : 1;
    }

    private void OnEnable()
    {
        GestoreSalvataggio.Registra(this);
        clienti.ClienteServito += RegistraVendita;
        clienti.ClientePerso += RegistraPerso;
        clienti.ManciaAlTavolo += RegistraMancia;
    }

    private void OnDisable()
    {
        GestoreSalvataggio.Rimuovi(this);
        clienti.ClienteServito -= RegistraVendita;
        clienti.ClientePerso -= RegistraPerso;
        clienti.ManciaAlTavolo -= RegistraMancia;
    }

    private void Update()
    {
        if (UltimoRiepilogo != null && InputGioco.ConfermaPremuto) UltimoRiepilogo = null;

        if (StatoAttuale == Stato.Aperto)
        {
            Ora += (oraChiusura - oraApertura) / durataGiornata * Time.deltaTime;
            clienti.FaiEntrare(OraDiPunta);

            if (Ora >= oraChiusura)
            {
                Ora = oraChiusura;
                Chiudi();
            }
        }
        else if (StatoAttuale == Stato.InChiusura && clienti.FilaVuota && !clienti.QualcunoATavola)
        {
            FinisciGiornata();
        }
    }

    public void Apri()
    {
        if (StatoAttuale != Stato.Chiuso) return;

        if (Giorno == 0)
        {
            if (!ObiettiviGiornoZero.TuttiFatti())
            {
                Notifiche.MostraErrore("Prima finisci i lavori: li trovi in alto a sinistra");
                return;
            }
            Giorno = 1;
            portafoglio.RitiraSpese(); // I lavori non pesano sul guadagno del primo giorno
        }

        UltimoRiepilogo = null;
        inCorso = new RiepilogoGiornata { giorno = Giorno };
        Ora = oraApertura;
        StatoAttuale = Stato.Aperto;
        clienti.IniziaGiornata();
        GestoreSalvataggio.MotivoBlocco = "Puoi salvare solo a locale chiuso";
        Notifiche.Mostra("Locale aperto: buon lavoro!");
        GestoreSuoni.Riproduci(Suono.Apertura);
    }

    /// <summary>Ferma i nuovi arrivi. La giornata finisce quando fila e tavoli sono vuoti.</summary>
    public void Chiudi()
    {
        if (StatoAttuale != Stato.Aperto) return;
        StatoAttuale = Stato.InChiusura;
        if (!clienti.FilaVuota) Notifiche.Mostra("Si chiude: servi gli ultimi clienti");
    }

    private void FinisciGiornata()
    {
        if (personale != null) inCorso.stipendi = personale.PagaStipendi();
        inCorso.spese = portafoglio.RitiraSpese();
        UltimoRiepilogo = inCorso;
        GestoreSuoni.Riproduci(Suono.FineGiornata);
        Giorno++;
        TornaChiuso();
    }

    private void TornaChiuso()
    {
        StatoAttuale = Stato.Chiuso; // L'ora resta quella di chiusura: fuori è ancora sera
        GestoreSalvataggio.MotivoBlocco = null;
    }

    private void RegistraVendita(Valutazione v)
    {
        portafoglio.Incassa(v.pagamento + v.mancia);
        inCorso.serviti++;
        inCorso.incasso += v.pagamento;
        inCorso.mance += v.mancia;
        inCorso.sommaPunteggi += v.punteggio;
    }

    private void RegistraPerso() => inCorso.persi++;

    private void RegistraMancia(int centesimi)
    {
        portafoglio.Incassa(centesimi);
        inCorso.mance += centesimi;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati) => dati.giorno = Giorno;

    public void Carica(DatiSalvataggio dati)
    {
        // Si può caricare anche a locale aperto: la giornata in corso viene annullata
        clienti.RimuoviTutti();
        UltimoRiepilogo = null;
        Giorno = Mathf.Max(0, dati.giorno);
        TornaChiuso();
        Ora = oraApertura;
    }
}
