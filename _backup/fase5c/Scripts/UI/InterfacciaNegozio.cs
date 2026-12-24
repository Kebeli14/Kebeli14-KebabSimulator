using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Schermata del computer: catalogo della merce e degli arredi. Mentre è aperta il mouse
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

    [Header("Schermata")]
    [SerializeField] private GameObject pannello;
    [SerializeField] private Text testoSaldo;
    [SerializeField] private Text testoTotale;
    [SerializeField] private Button bottoneOrdina;
    [SerializeField] private Button bottoneChiudi;

    [Header("Schede")]
    [SerializeField] private Button bottoneMerce;
    [SerializeField] private Button bottoneArredi;
    [SerializeField] private GameObject schedaMerce;
    [SerializeField] private GameObject schedaArredi;

    [Tooltip("Modelli da copiare: la griglia li dispone da sola.")]
    [SerializeField] private CartaProdotto modelloProdotto;
    [SerializeField] private CartaArredo modelloArredo;

    private const int ScatoleMassime = 9; // Per prodotto, in un solo ordine

    private readonly List<CartaProdotto> carteProdotti = new List<CartaProdotto>();
    private readonly List<CartaArredo> carteArredi = new List<CartaArredo>();
    private readonly Dictionary<Prodotto, int> carrello = new Dictionary<Prodotto, int>();
    private int frameApertura;
    private bool aperto;

    private void Start()
    {
        CreaCarte();
        bottoneOrdina.onClick.AddListener(Ordina);
        bottoneChiudi.onClick.AddListener(Chiudi);
        bottoneMerce.onClick.AddListener(() => MostraScheda(true));
        bottoneArredi.onClick.AddListener(() => MostraScheda(false));
        MostraScheda(true);
        pannello.SetActive(false);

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
            carta.Prepara(a, Piazza);
            carta.gameObject.SetActive(true);
            carteArredi.Add(carta);
        }
    }

    private void MostraScheda(bool merce)
    {
        schedaMerce.SetActive(merce);
        schedaArredi.SetActive(!merce);
        bottoneMerce.interactable = !merce;
        bottoneArredi.interactable = merce;
    }

    private void Piazza(Arredo arredo)
    {
        Chiudi();
        modalitaArredo.IniziaAcquisto(arredo);
    }

    public void Apri()
    {
        if (aperto) return;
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
        foreach (CartaArredo c in carteArredi) c.Aggiorna(portafoglio);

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
