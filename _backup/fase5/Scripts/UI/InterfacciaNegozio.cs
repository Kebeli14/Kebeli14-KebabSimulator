using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Schermata del computer. Mentre è aperta il mouse è libero e il giocatore sta fermo,
/// ma il tempo continua a scorrere. Si chiude con ESC, E o il pulsante.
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
    [SerializeField] private RigaNegozio modelloRiga;
    [SerializeField] private float altezzaRiga = 46f;
    [SerializeField] private Text testoSaldo;
    [SerializeField] private Text testoTotale;
    [SerializeField] private Button bottoneOrdina;
    [SerializeField] private Button bottoneChiudi;

    [Header("Schede")]
    [SerializeField] private Button bottoneMerce;
    [SerializeField] private Button bottoneArredi;
    [SerializeField] private GameObject schedaMerce;
    [SerializeField] private GameObject schedaArredi;
    [SerializeField] private CartaArredo modelloCarta;
    [SerializeField] private Vector2 passoCarte = new Vector2(430f, 58f);

    private const int CartePerColonna = 7;
    private const int ScatoleMassime = 9; // Per prodotto, in un solo ordine

    private readonly List<RigaNegozio> righe = new List<RigaNegozio>();
    private readonly List<CartaArredo> carte = new List<CartaArredo>();
    private readonly Dictionary<Prodotto, int> carrello = new Dictionary<Prodotto, int>();
    private int frameApertura;
    private bool aperto;

    private void Start()
    {
        CreaRighe();
        CreaCarte();
        bottoneMerce.onClick.AddListener(() => MostraScheda(true));
        bottoneArredi.onClick.AddListener(() => MostraScheda(false));
        MostraScheda(true);
        bottoneOrdina.onClick.AddListener(Ordina);
        bottoneChiudi.onClick.AddListener(Chiudi);
        pannello.SetActive(false);
    }

    private void CreaRighe()
    {
        modelloRiga.gameObject.SetActive(false);
        Vector2 partenza = ((RectTransform)modelloRiga.transform).anchoredPosition;

        foreach (Prodotto p in catalogo.prodotti)
        {
            if (p == null) continue;

            RigaNegozio riga = Instantiate(modelloRiga, modelloRiga.transform.parent);
            riga.name = "Riga " + p.nome;
            ((RectTransform)riga.transform).anchoredPosition = partenza - new Vector2(0f, altezzaRiga * righe.Count);
            riga.Prepara(p, CambiaQuantita);
            riga.gameObject.SetActive(true);
            righe.Add(riga);
        }
    }

    private void CreaCarte()
    {
        modelloCarta.gameObject.SetActive(false);
        Vector2 partenza = ((RectTransform)modelloCarta.transform).anchoredPosition;

        foreach (Arredo a in catalogo.arredi)
        {
            if (a == null || a.prefab == null) continue;
            if (carte.Count == CartePerColonna * 2)
            {
                Debug.LogWarning("Negozio: troppi arredi, gli ultimi non sono visibili.");
                break;
            }

            int colonna = carte.Count / CartePerColonna;
            int rigaCarta = carte.Count % CartePerColonna;
            CartaArredo carta = Instantiate(modelloCarta, modelloCarta.transform.parent);
            carta.name = "Carta " + a.nome;
            ((RectTransform)carta.transform).anchoredPosition = partenza + new Vector2(passoCarte.x * colonna, -passoCarte.y * rigaCarta);
            carta.Prepara(a, Piazza);
            carta.gameObject.SetActive(true);
            carte.Add(carta);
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
        foreach (RigaNegozio r in righe)
        {
            r.Aggiorna(NelCarrello(r.Prodotto), Magazzino.QuantitaDi(r.Prodotto), consegne.ScatoleInArrivo(r.Prodotto));
        }

        foreach (CartaArredo c in carte) c.Aggiorna(portafoglio);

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
        Notifiche.Mostra("Ordine inviato: arriva tra poco fuori dalla porta");
        Chiudi();
    }
}
