using System.Collections.Generic;
using UnityEngine;

/// <summary>Riceve gli ordini dal computer, li fa pagare e dopo un po' lascia le scatole fuori dalla porta.</summary>
[RequireComponent(typeof(Portafoglio))]
public class GestoreConsegne : MonoBehaviour, ISalvabile
{
    private class Consegna
    {
        public Prodotto prodotto;
        public int scatole;
        public float secondi;
    }

    [SerializeField] private Scatola prefabScatola;

    [Tooltip("Centro della zona consegne. Le scatole si allineano lungo la sua freccia rossa.")]
    [SerializeField] private Transform puntoConsegna;

    [Tooltip("Secondi tra l'ordine e l'arrivo.")]
    [SerializeField, Min(0f)] private float tempoConsegna = 25f;

    // Disposizione delle scatole: file da 5, fino a 4 strati
    private const int Colonne = 5;
    private const int Strati = 4;
    private const float PassoColonna = 0.6f;
    private const float PassoStrato = 0.38f;
    private static readonly Vector3 mezzaScatola = new Vector3(0.24f, 0.16f, 0.19f);

    private readonly List<Consegna> inViaggio = new List<Consegna>();
    private Portafoglio portafoglio;

    private void Awake() => portafoglio = GetComponent<Portafoglio>();
    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    public static int Totale(Dictionary<Prodotto, int> carrello)
    {
        int totale = 0;
        foreach (KeyValuePair<Prodotto, int> voce in carrello) totale += voce.Key.prezzo * voce.Value;
        return totale;
    }

    /// <summary>Paga e mette in viaggio il carrello. Restituisce false se i soldi non bastano.</summary>
    public bool Ordina(Dictionary<Prodotto, int> carrello)
    {
        int totale = Totale(carrello);
        if (totale == 0 || !portafoglio.Spendi(totale)) return false;

        foreach (KeyValuePair<Prodotto, int> voce in carrello)
        {
            if (voce.Value <= 0) continue;
            inViaggio.Add(new Consegna { prodotto = voce.Key, scatole = voce.Value, secondi = tempoConsegna });
        }
        return true;
    }

    /// <summary>Scatole di un prodotto già pagate ma non ancora arrivate.</summary>
    public int ScatoleInArrivo(Prodotto prodotto)
    {
        int totale = 0;
        foreach (Consegna c in inViaggio)
        {
            if (c.prodotto == prodotto) totale += c.scatole;
        }
        return totale;
    }

    private void Update()
    {
        bool arrivato = false;
        bool pieno = false;

        for (int i = inViaggio.Count - 1; i >= 0; i--)
        {
            Consegna c = inViaggio[i];
            c.secondi -= Time.deltaTime;
            if (c.secondi > 0f) continue;

            while (c.scatole > 0 && TrovaPosto(out Vector3 posto))
            {
                CreaScatola(c.prodotto, posto);
                c.scatole--;
                arrivato = true;
            }

            if (c.scatole == 0)
            {
                inViaggio.RemoveAt(i);
            }
            else
            {
                c.secondi = 5f; // Non c'è posto: il corriere riprova tra poco
                pieno = true;
            }
        }

        if (pieno) Notifiche.Mostra("Zona consegne piena: sposta le scatole");
        else if (arrivato) Notifiche.Mostra("Consegna arrivata fuori dalla porta");
        if (arrivato) GestoreSuoni.Riproduci(Suono.Consegna);
    }

    private void CreaScatola(Prodotto prodotto, Vector3 posto)
    {
        Scatola scatola = Instantiate(prefabScatola, posto, puntoConsegna.rotation);
        scatola.name = prefabScatola.name;
        scatola.Riempi(prodotto, prodotto.quantitaPerScatola);
        Physics.SyncTransforms(); // La prossima ricerca di posto deve già vedere questa scatola
    }

    private bool TrovaPosto(out Vector3 posto)
    {
        for (int strato = 0; strato < Strati; strato++)
        {
            for (int colonna = 0; colonna < Colonne; colonna++)
            {
                float x = (colonna - (Colonne - 1) / 2f) * PassoColonna;
                posto = puntoConsegna.TransformPoint(new Vector3(x, 0.2f + strato * PassoStrato, 0f));
                if (!Physics.CheckBox(posto, mezzaScatola, puntoConsegna.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            }
        }

        posto = Vector3.zero;
        return false;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        foreach (Consegna c in inViaggio)
        {
            dati.consegne.Add(new DatiConsegna { prodotto = c.prodotto.codice, scatole = c.scatole, secondi = c.secondi });
        }
    }

    public void Carica(DatiSalvataggio dati)
    {
        inViaggio.Clear();
        foreach (DatiConsegna d in dati.consegne)
        {
            Prodotto prodotto = GestoreSalvataggio.Catalogo != null ? GestoreSalvataggio.Catalogo.TrovaProdotto(d.prodotto) : null;
            if (prodotto != null) inViaggio.Add(new Consegna { prodotto = prodotto, scatole = d.scatole, secondi = d.secondi });
        }
    }
}
