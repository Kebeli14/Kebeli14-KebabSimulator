using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fama del locale, da 0 a 5 stelle. Ogni cliente lascia una recensione: chi è servito bene la
/// alza, chi se ne va arrabbiato la abbassa. Con più stelle arriva più gente e si sbloccano acquisti.
/// </summary>
[RequireComponent(typeof(GestoreClienti))]
public class Reputazione : MonoBehaviour, ISalvabile
{
    public const float StelleMassime = 5f;
    public const float ValoreIniziale = 25f; // Su 100
    private const int RecensioniMostrate = 6;

    [Tooltip("Quanto pesa ogni recensione: più è alto, più la reputazione cambia in fretta.")]
    [SerializeField, Range(0.001f, 0.1f)] private float pesoRecensione = 0.015f;

    [Tooltip("Punti persi (su 100) per ogni cliente che se ne va senza kebab.")]
    [SerializeField, Min(0f)] private float penaClientePerso = 1.5f;

    [Header("Affluenza")]
    [Tooltip("Moltiplica l'attesa tra un cliente e l'altro, da 0 a 5 stelle.")]
    [SerializeField] private float attesaSenzaStelle = 1.35f;
    [SerializeField] private float attesaCinqueStelle = 0.65f;

    private static readonly string[] ottime = { "Tutto perfetto, ci torno domani!", "Il migliore della città.", "Tutto cotto a puntino, gentilissimi.", "Finalmente un posto come si deve!" };
    private static readonly string[] buone = { "Buono, ma mancava qualcosa.", "Non male, si può migliorare.", "Buono, un po' distratti con l'ordine." };
    private static readonly string[] scarse = { "Si può fare di meglio...", "Non era quello che avevo chiesto.", "Così così, per quel prezzo." };
    private static readonly string[] pessime = { "Me ne sono andato a mani vuote.", "Attesa infinita!", "Mai più." };
    private static readonly string[] sporche = { "Buono, ma il locale è sporco.", "Tavoli e pavimento da pulire!" };

    private static readonly string[] care = { "Buono, ma troppo caro.", "Che prezzi!", "Per quella cifra mi aspettavo di più." };

    private GestoreClienti clienti;
    private Listino listino;
    private float valore = ValoreIniziale;
    private readonly List<DatiRecensione> recensioni = new List<DatiRecensione>();

    public float Stelle => valore / 100f * StelleMassime;

    /// <summary>Dalla più recente.</summary>
    public IReadOnlyList<DatiRecensione> Recensioni => recensioni;

    public static string Scrivi(float stelle) => stelle.ToString("0.0").Replace('.', ',');

    private void Awake()
    {
        clienti = GetComponent<GestoreClienti>();
        listino = GetComponent<Listino>();
    }

    private void OnEnable()
    {
        GestoreSalvataggio.Registra(this);
        clienti.ClienteServito += Servito;
        clienti.ClientePerso += Perso;
        AggiornaAffluenza();
    }

    private void OnDisable()
    {
        GestoreSalvataggio.Rimuovi(this);
        clienti.ClienteServito -= Servito;
        clienti.ClientePerso -= Perso;
    }

    private void Servito(Valutazione v)
    {
        // Lo sporco toglie fino al 30% al giudizio, anche con un kebab perfetto
        float pulito = Pulizia.Punteggio() / (float)Pulizia.Massimo;
        float voto = v.punteggio * Mathf.Lerp(0.7f, 1f, pulito);

        // Un conto salato toglie altri punti
        float scontento = listino != null ? listino.Scontento : 0f;
        voto = Mathf.Max(0f, voto - scontento);
        valore = Mathf.Lerp(valore, voto * 100f, pesoRecensione);

        string[] frasi = voto >= 0.92f ? ottime : scontento > 0.05f ? care : pulito < 0.6f ? sporche : voto >= 0.68f ? buone : scarse;
        Recensisci(voto * StelleMassime, frasi);
    }

    private void Perso()
    {
        valore = Mathf.Max(0f, valore - penaClientePerso);
        Recensisci(1f, pessime);
    }

    private void Recensisci(float stelle, string[] frasi)
    {
        recensioni.Insert(0, new DatiRecensione { stelle = Mathf.Clamp(Mathf.RoundToInt(stelle), 1, 5), testo = frasi[Random.Range(0, frasi.Length)] });
        if (recensioni.Count > RecensioniMostrate) recensioni.RemoveAt(recensioni.Count - 1);
        AggiornaAffluenza();
    }

    private void AggiornaAffluenza() => clienti.MoltiplicatoreAttesa = Mathf.Lerp(attesaSenzaStelle, attesaCinqueStelle, valore / 100f);

    public void Salva(DatiSalvataggio dati)
    {
        dati.reputazione = valore;
        dati.recensioni.AddRange(recensioni);
    }

    public void Carica(DatiSalvataggio dati)
    {
        valore = Mathf.Clamp(dati.reputazione, 0f, 100f);
        recensioni.Clear();
        recensioni.AddRange(dati.recensioni);
        AggiornaAffluenza();
    }
}
