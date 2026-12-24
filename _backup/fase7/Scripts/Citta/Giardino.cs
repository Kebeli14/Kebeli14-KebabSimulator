using UnityEngine;

/// <summary>
/// Giardino accanto al locale. All'inizio è chiuso e incolto: si compra dal cancello con E,
/// poi si arreda come il locale e i clienti ci possono mangiare.
/// </summary>
public class Giardino : MonoBehaviour, IInteragibile, ISalvabile
{
    [Header("Collegamenti")]
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private NavigazioneLocale navigazione;
    [SerializeField] private AreaArredabile area;

    [Tooltip("Visibile finché non è comprato: cancello chiuso, cartello, erbacce.")]
    [SerializeField] private GameObject bloccato;

    [Tooltip("Visibile dopo l'acquisto: cancello aperto.")]
    [SerializeField] private GameObject sbloccato;

    [Tooltip("Prezzo in centesimi.")]
    [SerializeField, Min(0)] private int prezzo = 30000;

    public bool Comprato { get; private set; }

    private void Awake() => Applica(false);
    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    private void Applica(bool comprato)
    {
        Comprato = comprato;
        bloccato.SetActive(!comprato);
        sbloccato.SetActive(comprato);
        area.enabled = comprato;
    }

    public string Suggerimento(Interazione giocatore) => Comprato ? null : "Compra il giardino (" + Euro.Formatta(prezzo) + ")";

    public void Interagisci(Interazione giocatore)
    {
        // Il fido serve per la merce: un acquisto così grande si fa solo con soldi veri
        if (portafoglio.Centesimi < prezzo || !portafoglio.Spendi(prezzo))
        {
            Notifiche.MostraErrore("Ti mancano " + Euro.Formatta(prezzo - portafoglio.Centesimi));
            return;
        }

        Applica(true);
        navigazione.Ricostruisci(); // Il cancello aperto cambia i percorsi
        GestoreSuoni.Riproduci(Suono.ObiettivoFatto);
        Notifiche.Mostra("Il giardino è tuo! Arredalo con [B]");
    }

    public void Salva(DatiSalvataggio dati) => dati.giardino = Comprato;
    public void Carica(DatiSalvataggio dati) => Applica(dati.giardino);
}
