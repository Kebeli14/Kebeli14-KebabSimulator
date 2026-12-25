using UnityEngine;

/// <summary>
/// Base delle postazioni con una scorta (vaschette, bottiglie, piadine, carta).
/// Gestisce quantità, rifornimento dalle scatole e salvataggio: le classi figlie
/// dicono solo cosa succede quando il giocatore le usa.
/// </summary>
public abstract class Postazione : MonoBehaviour, IInteragibile, IInformazione, IRifornibile, ISalvabile
{
    [Header("Scorta")]
    [SerializeField] private Prodotto prodotto;
    [SerializeField] private string id;
    [SerializeField, Min(1)] private int capacita = 40;
    [SerializeField, Min(0)] private int quantitaIniziale = 20;

    [Tooltip("Pezzi che spariscono man mano che la scorta finisce.")]
    [SerializeField] private GameObject[] pezziVisibili;

    public Prodotto Prodotto => prodotto;
    public int Quantita { get; private set; }
    public bool ScortaBassa => Quantita <= capacita / 2; // Ci sta una scatola intera

    /// <summary>Testo dell'azione possibile, o null. Chiamato solo se c'è scorta.</summary>
    protected abstract string Azione(Interazione giocatore);

    /// <summary>Esegue l'azione. La scorta viene scalata di uno subito dopo.</summary>
    protected abstract void Esegui(Interazione giocatore);

    protected void AssegnaId(string nuovo) => id = nuovo;

    protected virtual void Awake() => ImpostaQuantita(quantitaIniziale);

    private void OnEnable()
    {
        GestoreSalvataggio.Registra(this);
        Magazzino.Registra(this);
    }

    private void OnDisable()
    {
        GestoreSalvataggio.Rimuovi(this);
        Magazzino.Rimuovi(this);
    }

    /// <summary>Usato dal cuoco: toglie un'unità, se c'è.</summary>
    public bool PrendiUna()
    {
        if (Quantita <= 0) return false;
        ImpostaQuantita(Quantita - 1);
        return true;
    }

    private void ImpostaQuantita(int nuova)
    {
        Quantita = Mathf.Clamp(nuova, 0, capacita);
        if (pezziVisibili == null) return;

        int visibili = Mathf.CeilToInt((float)Quantita / capacita * pezziVisibili.Length);
        for (int i = 0; i < pezziVisibili.Length; i++)
        {
            if (pezziVisibili[i] != null) pezziVisibili[i].SetActive(i < visibili);
        }
    }

    // ---------- Interazione ----------

    /// <summary>Riga informativa mostrata anche quando non si può fare nulla.</summary>
    public string Informazione
    {
        get
        {
            if (prodotto == null) return null;
            if (Quantita == 0) return prodotto.nome + ": finito, ordinalo al computer";
            return prodotto.nome + ": " + Quantita + "/" + capacita;
        }
    }

    public string Suggerimento(Interazione giocatore)
    {
        Scatola scatola = giocatore.ScatolaInMano;
        if (scatola != null) return PuoRicevere(scatola) ? "Riempi " + prodotto.nome : null;

        return Quantita > 0 ? Azione(giocatore) : null;
    }

    public void Interagisci(Interazione giocatore)
    {
        Scatola scatola = giocatore.ScatolaInMano;
        if (scatola != null)
        {
            Rifornisci(scatola);
            return;
        }

        Esegui(giocatore);
        ImpostaQuantita(Quantita - 1);
    }

    /// <summary>Ciò che non ci sta rimane nella scatola.</summary>
    public void Rifornisci(Scatola scatola)
    {
        ImpostaQuantita(Quantita + scatola.Preleva(capacita - Quantita));
        GestoreSuoni.Riproduci(Suono.Riempi, transform.position);
    }

    public bool PuoRicevere(Scatola scatola)
    {
        return prodotto != null && !scatola.Vuota && scatola.Prodotto == prodotto && Quantita < capacita;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati) => dati.postazioni.Add(new DatiPostazione { id = id, quantita = Quantita });

    public void Carica(DatiSalvataggio dati)
    {
        DatiPostazione mia = dati.postazioni.Find(p => p.id == id);
        if (mia != null) ImpostaQuantita(mia.quantita);
    }
}
