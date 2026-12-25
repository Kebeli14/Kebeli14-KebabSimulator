using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scheda del computer con reputazione, recensioni, traguardi, personale ed espansioni.</summary>
public class SchedaGestione : MonoBehaviour
{
    [SerializeField] private Reputazione reputazione;
    [SerializeField] private GestorePersonale personale;
    [SerializeField] private GestoreTraguardi traguardi;
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private Espansione[] espansioni;

    [SerializeField] private Text testoReputazione;
    [SerializeField] private Text testoRecensioni;
    [SerializeField] private RigaGestione modelloRiga;
    [SerializeField] private float altezzaRiga = 96f;

    private const float Intervallo = 0.25f;

    private readonly List<RigaGestione> righe = new List<RigaGestione>();
    private readonly StringBuilder testo = new StringBuilder();
    private float prossimo;

    private void Awake()
    {
        modelloRiga.gameObject.SetActive(false);
        foreach (GestorePersonale.Ruolo r in personale.Ruoli)
        {
            GestorePersonale.Ruolo ruolo = r;
            CreaRiga().Prepara(() =>
            {
                if (personale.Assunto(ruolo)) personale.Licenzia(ruolo);
                else personale.Assumi(ruolo);
                prossimo = 0f;
            });
        }
        foreach (Espansione e in espansioni)
        {
            Espansione espansione = e;
            CreaRiga().Prepara(() =>
            {
                espansione.Compra();
                prossimo = 0f;
            });
        }
    }

    private RigaGestione CreaRiga()
    {
        RigaGestione riga = Instantiate(modelloRiga, modelloRiga.transform.parent);
        RectTransform rect = (RectTransform)riga.transform;
        rect.anchoredPosition = ((RectTransform)modelloRiga.transform).anchoredPosition - new Vector2(0f, altezzaRiga * righe.Count);
        riga.gameObject.SetActive(true);
        righe.Add(riga);
        return riga;
    }

    private void OnEnable() => prossimo = 0f;

    private void Update()
    {
        if (Time.unscaledTime < prossimo) return;
        prossimo = Time.unscaledTime + Intervallo;

        ScriviReputazione();
        int i = 0;
        foreach (GestorePersonale.Ruolo r in personale.Ruoli)
        {
            bool assunto = personale.Assunto(r);
            righe[i++].Aggiorna(r.nome + (assunto ? "  (assunto)" : ""), r.descrizione + "\n" + Euro.Formatta(r.stipendio) + " al giorno",
                assunto ? "Licenzia" : "Assumi", true);
        }
        foreach (Espansione e in espansioni)
        {
            bool stelle = reputazione.Stelle >= e.StelleMinime;
            string prezzo = stelle ? Euro.Formatta(e.Prezzo) : Euro.Formatta(e.Prezzo) + ", servono " + Reputazione.Scrivi(e.StelleMinime) + " stelle";
            righe[i++].Aggiorna(e.Nome, e.Descrizione + "\n" + (e.Comprata ? "Già tuo" : prezzo),
                e.Comprata ? "Fatto" : "Compra", !e.Comprata && stelle && portafoglio.Centesimi >= e.Prezzo);
        }
    }

    private void ScriviReputazione()
    {
        testoReputazione.text = "Reputazione: " + Reputazione.Scrivi(reputazione.Stelle) + " stelle su 5";

        testo.Clear();
        testo.Append("Traguardi: ").Append(traguardi.Fatti).Append('/').Append(traguardi.Totali).Append('\n');
        testo.Append(traguardi.Prossimo != null ? "Prossimo: " + traguardi.Prossimo : "Li hai raggiunti tutti!");
        testo.Append("\n\n<b>Ultime recensioni</b>\n");
        if (reputazione.Recensioni.Count == 0) testo.Append("Ancora nessuna: apri il locale!");
        foreach (DatiRecensione r in reputazione.Recensioni) testo.Append(r.stelle).Append("/5  ").Append(r.testo).Append('\n');
        testoRecensioni.text = testo.ToString();
    }
}
