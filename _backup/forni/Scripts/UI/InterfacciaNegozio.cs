using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Schermata del computer: catalogo di merce, arredi e finiture. Mentre è aperta il mouse
/// è libero e il giocatore sta fermo, ma il tempo continua a scorrere.
/// Si chiude con ESC, E o il pulsante.
/// </summary>
public class InterfacciaNegozio : MonoBehaviour
{
    [Header("Collegamenti")]
    [SerializeField] private Catalogo catalogo;
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private GestoreConsegne consegne;
    [SerializeField] private ModalitaArredo modalitaArredo;
    [SerializeField] private ModalitaPittura modalitaPittura;
    [SerializeField] private Reputazione reputazione;

    [Header("Schermata")]
    [SerializeField] private GameObject pannello;
    [SerializeField] private Text testoSaldo;
    [SerializeField] private Text testoTotale;
    [SerializeField] private Button bottoneOrdina;
    [SerializeField] private Button bottoneChiudi;

    [Header("Schede")]
    [SerializeField] private Button bottoneMerce;
    [SerializeField] private Button bottoneArredi;
    [SerializeField] private Button bottoneFiniture;
    [SerializeField] private Button bottoneGestione;
    [SerializeField] private Button bottoneMenu;
    [SerializeField] private GameObject schedaMerce;
    [SerializeField] private GameObject schedaArredi;
    [SerializeField] private GameObject schedaFiniture;
    [SerializeField] private GameObject schedaGestione;
    [SerializeField] private GameObject schedaMenu;

    [Tooltip("Modelli da copiare: la griglia li dispone da sola.")]
    [SerializeField] private CartaProdotto modelloProdotto;
    [SerializeField] private CartaArredo modelloArredo;
    [SerializeField] private CartaArredo modelloFinitura;

    private const int ScatoleMassime = 9; // Per prodotto, in un solo ordine

    private readonly List<CartaProdotto> carteProdotti = new List<CartaProdotto>();
    private readonly List<CartaArredo> carteArredi = new List<CartaArredo>();
    private readonly Dictionary<Prodotto, int> carrello = new Dictionary<Prodotto, int>();
    private int frameApertura;
    private bool aperto;

    /// <summary>Falso se la schermata è di una versione precedente e le mancano dei pezzi.</summary>
    private bool Completa => modelloProdotto != null && modelloArredo != null && modelloFinitura != null
                             && bottoneFiniture != null && schedaFiniture != null && modalitaPittura != null
                             && bottoneGestione != null && schedaGestione != null && reputazione != null
                             && bottoneMenu != null && schedaMenu != null;

    private void Start()
    {
        // Prima di tutto l'uscita: qualunque cosa succeda dopo, dal computer si deve poter uscire
        bottoneChiudi.onClick.AddListener(Chiudi);
        pannello.SetActive(false);
        if (!Completa) return;

        CreaCarte();
        bottoneOrdina.onClick.AddListener(Ordina);
        bottoneMerce.onClick.AddListener(() => MostraScheda(schedaMerce));
        bottoneArredi.onClick.AddListener(() => MostraScheda(schedaArredi));
        bottoneFiniture.onClick.AddListener(() => MostraScheda(schedaFiniture));
        bottoneGestione.onClick.AddListener(() => MostraScheda(schedaGestione));
        bottoneMenu.onClick.AddListener(() => MostraScheda(schedaMenu));
        MostraScheda(schedaMerce);

        // Click udibile su ogni pulsante, tranne Ordina che ha il suo suono
        foreach (Button b in pannello.GetComponentsInChildren<Button>(true))
        {
            if (b != bottoneOrdina) b.onClick.AddListener(() => GestoreSuoni.Riproduci(Suono.Click));
        }
    }

    private void CreaCarte()
    {
        modelloProdotto.gameObject.SetActive(false);
        foreach (Prodotto p in catalogo.prodotti)
        {
            if (p == null) continue;
            CartaProdotto carta = Instantiate(modelloProdotto, modelloProdotto.transform.parent);
            carta.name = p.nome;
            carta.Prepara(p, CambiaQuantita);
            carta.gameObject.SetActive(true);
            carteProdotti.Add(carta);
        }

        modelloArredo.gameObject.SetActive(false);
        foreach (Arredo a in catalogo.arredi)
        {
            if (a == null || a.prefab == null) continue;
            CartaArredo carta = Instantiate(modelloArredo, modelloArredo.transform.parent);
            carta.name = a.nome;
            carta.Prepara(a.icona, a.nome, Euro.Formatta(a.prezzo), a.prezzo, a.stelleMinime, () => Piazza(a));
            carta.gameObject.SetActive(true);
            carteArredi.Add(carta);
        }

        modelloFinitura.gameObject.SetActive(false);
        foreach (Finitura f in catalogo.finiture)
        {
            if (f == null || f.rovinata) continue;
            CartaArredo carta = Instantiate(modelloFinitura, modelloFinitura.transform.parent);
            carta.name = f.nome;
            carta.Prepara(f.icona, f.nome, Euro.Formatta(f.prezzoAlMetro) + " al m²", f.prezzoAlMetro, 0f, () => Rinnova(f));
            carta.gameObject.SetActive(true);
            carteArredi.Add(carta);
        }
    }

    private void MostraScheda(GameObject scelta)
    {
        schedaMerce.SetActive(scelta == schedaMerce);
        schedaArredi.SetActive(scelta == schedaArredi);
        schedaFiniture.SetActive(scelta == schedaFiniture);
        schedaGestione.SetActive(scelta == schedaGestione);
        schedaMenu.SetActive(scelta == schedaMenu);
        bottoneMerce.interactable = scelta != schedaMerce;
        bottoneArredi.interactable = scelta != schedaArredi;
        bottoneFiniture.interactable = scelta != schedaFiniture;
        bottoneGestione.interactable = scelta != schedaGestione;
        bottoneMenu.interactable = scelta != schedaMenu;
    }

    private void Rinnova(Finitura finitura)
    {
        Chiudi();
        modalitaPittura.Inizia(finitura);
    }

    private void Piazza(Arredo arredo)
    {
        Chiudi();
        modalitaArredo.IniziaAcquisto(arredo);
    }

    public void Apri()
    {
        if (aperto) return;
        if (!Completa)
        {
            Notifiche.MostraErrore("Computer da aggiornare: in Unity usa Kebab Simulator > Prepara scena");
            return;
        }

        aperto = true;
        frameApertura = Time.frameCount;
        pannello.SetActive(true);
        InputGioco.ApriMenu();
        GestoreSuoni.Riproduci(Suono.Click);
    }

    public void Chiudi()
    {
        if (!aperto) return;
        aperto = false;
        pannello.SetActive(false);
        InputGioco.ChiudiMenu();
    }

    private void Update()
    {
        if (!aperto) return;

        // Il tasto E che ha aperto la schermata non deve anche chiuderla
        bool chiudi = InputGioco.EscPremuto || InputGioco.InteragisciPremuto;
        if (chiudi && Time.frameCount != frameApertura)
        {
            Chiudi();
            return;
        }

        Aggiorna(); // Scorte e consegne cambiano anche mentre si guarda la schermata
    }

    private int NelCarrello(Prodotto p) => carrello.TryGetValue(p, out int quanti) ? quanti : 0;

    private void CambiaQuantita(Prodotto p, int differenza)
    {
        carrello[p] = Mathf.Clamp(NelCarrello(p) + differenza, 0, ScatoleMassime);
    }

    private void Aggiorna()
    {
        foreach (CartaProdotto c in carteProdotti)
        {
            c.Aggiorna(NelCarrello(c.Prodotto), Magazzino.QuantitaDi(c.Prodotto), consegne.ScatoleInArrivo(c.Prodotto));
        }
        foreach (CartaArredo c in carteArredi) c.Aggiorna(portafoglio, reputazione.Stelle);

        int totale = GestoreConsegne.Totale(carrello);
        bool puoPagare = portafoglio.PuoSpendere(totale);

        testoSaldo.text = "Saldo " + Euro.Formatta(portafoglio.Centesimi) + "   Fido " + Euro.Formatta(portafoglio.Fido);
        testoTotale.text = "Totale " + Euro.Formatta(totale) + (puoPagare ? "" : "  -  soldi insufficienti");
        testoTotale.color = puoPagare ? Color.white : new Color(1f, 0.45f, 0.35f);
        bottoneOrdina.interactable = totale > 0 && puoPagare;
    }

    private void Ordina()
    {
        if (!consegne.Ordina(carrello)) return;
        carrello.Clear();
        GestoreSuoni.Riproduci(Suono.OrdineInviato);
        Notifiche.Mostra("Ordine inviato: arriva tra poco fuori dalla porta");
        Chiudi();
    }
}
