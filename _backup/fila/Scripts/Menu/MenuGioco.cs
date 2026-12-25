using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu iniziale e menu di pausa. All'avvio mostra la strada del locale; durante il gioco
/// si apre con ESC e ferma il tempo. "Torna al menu" ricarica la scena da capo.
/// </summary>
[DefaultExecutionOrder(-200)] // Prima del giocatore, che altrimenti bloccherebbe il mouse
public class MenuGioco : MonoBehaviour
{
    private enum Stato { Iniziale, InGioco, Pausa }

    [Tooltip("Spento: premendo Play si entra subito in una partita nuova. Comodo per fare prove.")]
    [SerializeField] private bool mostraAllAvvio = true;

    [Header("Collegamenti")]
    [SerializeField] private GestoreSalvataggio salvataggio;
    [SerializeField] private Canvas canvasMenu;
    [SerializeField] private Canvas canvasGioco;
    [SerializeField] private Camera cameraGiocatore;
    [SerializeField] private Camera cameraMenu;
    [SerializeField] private Light sole;

    [Header("Pagine")]
    [SerializeField] private GameObject velo; // Scurisce il gioco in pausa
    [SerializeField] private GameObject paginaIniziale;
    [SerializeField] private GameObject paginaPausa;
    [SerializeField] private GameObject paginaImpostazioni;
    [SerializeField] private GameObject paginaConferma;
    [SerializeField] private Text testoPartita;
    [SerializeField] private Text testoAvviso;

    [Header("Menu iniziale")]
    [SerializeField] private Button continua;
    [SerializeField] private Button nuovaPartita;
    [SerializeField] private Button impostazioniIniziale;
    [SerializeField] private Button esciIniziale;

    [Header("Pausa")]
    [SerializeField] private Button riprendi;
    [SerializeField] private Button salva;
    [SerializeField] private Button carica;
    [SerializeField] private Button impostazioniPausa;
    [SerializeField] private Button tornaAlMenu;
    [SerializeField] private Button esciPausa;

    [Header("Impostazioni e conferma")]
    [SerializeField] private RigaImpostazione rigaVolume;
    [SerializeField] private RigaImpostazione rigaMouse;
    [SerializeField] private RigaImpostazione rigaSchermo;
    [SerializeField] private RigaImpostazione rigaGrafica;
    [SerializeField] private Button indietro;
    [SerializeField] private Text testoConferma;
    [SerializeField] private Button conferma;
    [SerializeField] private Text testoBottoneConferma;
    [SerializeField] private Button annulla;

    private static bool tornaAlMenuIniziale;   // Resta vero mentre la scena si ricarica
    private static bool schermoGiaApplicato;

    private Stato stato;
    private Action daConfermare;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera()
    {
        tornaAlMenuIniziale = false;
        schermoGiaApplicato = false;
    }

    private void Awake()
    {
        FermaTempo(false);
        CollegaBottoni();
        CollegaImpostazioni();

        Impostazioni.ApplicaVolume();
        ApplicaGrafica();
        if (!schermoGiaApplicato) Impostazioni.ApplicaSchermo();
        schermoGiaApplicato = true;

        if (mostraAllAvvio || tornaAlMenuIniziale) Mostra(Stato.Iniziale);
        else ImpostaStato(Stato.InGioco);
        tornaAlMenuIniziale = false;
    }

    private void OnEnable() => Notifiche.NuovoMessaggio += ScriviAvviso;
    private void OnDisable() => Notifiche.NuovoMessaggio -= ScriviAvviso;
    private void OnDestroy() => FermaTempo(false);

    private void CollegaBottoni()
    {
        continua.onClick.AddListener(Carica);
        nuovaPartita.onClick.AddListener(NuovaPartita);
        impostazioniIniziale.onClick.AddListener(() => MostraPagina(paginaImpostazioni));
        esciIniziale.onClick.AddListener(Esci);

        riprendi.onClick.AddListener(Gioca);
        salva.onClick.AddListener(() => salvataggio.Salva());
        carica.onClick.AddListener(() => ConfermaSeServe("Carica", Carica));
        impostazioniPausa.onClick.AddListener(() => MostraPagina(paginaImpostazioni));
        tornaAlMenu.onClick.AddListener(() => ConfermaSeServe("Torna al menu", RicaricaScena));
        esciPausa.onClick.AddListener(() => ConfermaSeServe("Esci", Esci));

        indietro.onClick.AddListener(PaginaPrincipale);
        annulla.onClick.AddListener(PaginaPrincipale);
        conferma.onClick.AddListener(() => daConfermare?.Invoke());

        foreach (Button b in canvasMenu.GetComponentsInChildren<Button>(true))
        {
            b.onClick.AddListener(() => GestoreSuoni.Riproduci(Suono.Click));
        }
    }

    private void CollegaImpostazioni()
    {
        rigaVolume.Prepara(() => Impostazioni.Volume * 10 + "%", verso =>
        {
            Impostazioni.Volume += verso;
            Impostazioni.ApplicaVolume();
        });
        rigaMouse.Prepara(() => Impostazioni.Sensibilita * 10 + "%", verso => Impostazioni.Sensibilita += verso);
        rigaSchermo.Prepara(() => Impostazioni.SchermoIntero ? "Intero" : "Finestra", verso =>
        {
            Impostazioni.SchermoIntero = !Impostazioni.SchermoIntero;
            Impostazioni.ApplicaSchermo();
        });
        rigaGrafica.Prepara(() => Impostazioni.NomeGrafica, verso =>
        {
            Impostazioni.Grafica += verso;
            ApplicaGrafica();
            Impostazioni.ApplicaSchermo();
        });
    }

    private void ApplicaGrafica() => Impostazioni.ApplicaGrafica(sole, new[] { cameraGiocatore, cameraMenu });

    private void Update()
    {
        if (!InputGioco.EscPremuto) return;

        if (stato == Stato.InGioco)
        {
            // Con il computer aperto ESC chiude quello
            if (!InputGioco.MenuAperto) Mostra(Stato.Pausa);
        }
        else if (paginaImpostazioni.activeSelf || paginaConferma.activeSelf)
        {
            PaginaPrincipale();
        }
        else if (stato == Stato.Pausa)
        {
            Gioca();
        }
    }

#if !UNITY_EDITOR
    // Passando a un'altra finestra il gioco si mette in pausa da solo
    private void OnApplicationFocus(bool attivo)
    {
        if (!attivo && stato == Stato.InGioco && !InputGioco.MenuAperto) Mostra(Stato.Pausa);
    }
#endif

    // ---------- Stati ----------

    private void Mostra(Stato nuovo)
    {
        ImpostaStato(nuovo);
        InputGioco.ApriMenu();
        PaginaPrincipale();
    }

    private void Gioca()
    {
        ImpostaStato(Stato.InGioco);
        InputGioco.ChiudiMenu();
    }

    private void ImpostaStato(Stato nuovo)
    {
        stato = nuovo;
        bool iniziale = nuovo == Stato.Iniziale;
        canvasMenu.enabled = nuovo != Stato.InGioco;
        canvasGioco.enabled = nuovo == Stato.InGioco;
        cameraMenu.gameObject.SetActive(iniziale);
        cameraGiocatore.enabled = !iniziale;
        velo.SetActive(nuovo == Stato.Pausa);
        FermaTempo(nuovo == Stato.Pausa);
    }

    private static void FermaTempo(bool fermo)
    {
        Time.timeScale = fermo ? 0f : 1f;
        AudioListener.pause = fermo;
    }

    // ---------- Pagine ----------

    private void PaginaPrincipale()
    {
        PlayerPrefs.Save(); // Uscendo dalle impostazioni
        MostraPagina(stato == Stato.Iniziale ? paginaIniziale : paginaPausa);

        if (stato == Stato.Iniziale)
        {
            string riassunto = GestoreSalvataggio.Riassunto();
            continua.interactable = riassunto != null;
            testoPartita.text = riassunto ?? "Nessuna partita salvata";
        }
        else
        {
            testoPartita.text = "In pausa";
            salva.interactable = GestoreSalvataggio.MotivoBlocco == null;
            carica.interactable = GestoreSalvataggio.Riassunto() != null;
            ScriviAvviso(GestoreSalvataggio.MotivoBlocco ?? "");
        }
    }

    private void MostraPagina(GameObject scelta)
    {
        paginaIniziale.SetActive(scelta == paginaIniziale);
        paginaPausa.SetActive(scelta == paginaPausa);
        paginaImpostazioni.SetActive(scelta == paginaImpostazioni);
        paginaConferma.SetActive(scelta == paginaConferma);
        testoAvviso.text = "";
    }

    private void ScriviAvviso(string testo)
    {
        if (stato == Stato.InGioco) return;
        testoAvviso.text = testo;
        carica.interactable = GestoreSalvataggio.Riassunto() != null; // Dopo il primo salvataggio si può caricare
    }

    private void Conferma(string domanda, string azione, Action seConfermato)
    {
        testoConferma.text = domanda;
        testoBottoneConferma.text = azione;
        daConfermare = seConfermato;
        MostraPagina(paginaConferma);
    }

    /// <summary>Chiede conferma solo se c'è qualcosa da perdere.</summary>
    private void ConfermaSeServe(string azione, Action cosa)
    {
        if (!salvataggio.ProgressiNonSalvati)
        {
            cosa();
            return;
        }

        string domanda = "Quello che hai fatto dopo l'ultimo salvataggio andrà perso.";
        if (GestoreSalvataggio.MotivoBlocco != null) domanda += "\n\nPer salvare devi prima finire la giornata.";
        Conferma(domanda, azione, cosa);
    }

    // ---------- Azioni ----------

    private void NuovaPartita()
    {
        // La scena è appena stata caricata: per una partita nuova basta iniziare a giocare
        if (GestoreSalvataggio.Riassunto() == null) Gioca();
        else Conferma("Ricominci dal Giorno 0.\n\nLa partita salvata resta finché non salvi di nuovo.", "Ricomincia", Gioca);
    }

    private void Carica()
    {
        PaginaPrincipale(); // Se il caricamento non riesce si resta qui, con il motivo scritto in basso
        if (salvataggio.Carica()) Gioca();
    }

    private void RicaricaScena()
    {
        tornaAlMenuIniziale = true;
        FermaTempo(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private static void Esci()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
