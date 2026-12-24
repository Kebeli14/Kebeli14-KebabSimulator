using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scatola consegnata dal fornitore. Si porta alla postazione giusta per riempirla;
/// quando è vuota va buttata nel cestino.
/// </summary>
[RequireComponent(typeof(OggettoRaccoglibile))]
public class Scatola : MonoBehaviour, IStatoOggetto, IScorta
{
    [SerializeField] private Renderer nastro;
    [SerializeField] private Text[] etichette;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private OggettoRaccoglibile oggetto;

    public Prodotto Prodotto { get; private set; }
    public int Quantita { get; private set; }
    public bool Vuota => Quantita <= 0;

    private void Awake() => oggetto = GetComponent<OggettoRaccoglibile>();
    private void OnEnable() => Magazzino.Registra(this);
    private void OnDisable() => Magazzino.Rimuovi(this);

    public void Riempi(Prodotto prodotto, int quantita)
    {
        Prodotto = prodotto;
        Quantita = prodotto != null ? Mathf.Max(0, quantita) : 0;
        AggiornaAspetto();
    }

    /// <summary>Toglie fino a "richiesta" unità e restituisce quante ne ha date davvero.</summary>
    public int Preleva(int richiesta)
    {
        int date = Mathf.Clamp(richiesta, 0, Quantita);
        Quantita -= date;
        AggiornaAspetto();
        return date;
    }

    private void AggiornaAspetto()
    {
        if (Vuota) oggetto.Descrivi("Scatola vuota", "buttala nel cestino");
        else oggetto.Descrivi("Scatola di " + Prodotto.nome, Quantita + " " + Prodotto.unita);

        foreach (Text t in etichette) t.text = Vuota ? "VUOTA" : Prodotto.nome.ToUpper() + "\n" + Quantita;

        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, Vuota ? new Color(0.55f, 0.45f, 0.32f) : Prodotto.colore);
        nastro.SetPropertyBlock(blocco);
    }

    // ---------- Salvataggio ----------

    public void Scrivi(DatiOggetto dati)
    {
        dati.prodotto = Prodotto != null ? Prodotto.codice : "";
        dati.quantita = Quantita;
    }

    public void Leggi(DatiOggetto dati)
    {
        Catalogo catalogo = GestoreSalvataggio.Catalogo;
        Riempi(catalogo != null ? catalogo.TrovaProdotto(dati.prodotto) : null, dati.quantita);
    }
}
