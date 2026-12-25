using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>In alto a sinistra: giorno, ora, stelle e ordine attuale. Al centro: riepilogo di fine giornata.</summary>
public class InterfacciaGiornata : MonoBehaviour
{
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private GestoreClienti clienti;
    [SerializeField] private Reputazione reputazione;
    [SerializeField] private GestoreTraguardi traguardi;

    [SerializeField] private Text testoStato;
    [SerializeField] private Text testoOrdine;
    [SerializeField] private GameObject pannelloRiepilogo;
    [SerializeField] private Text testoRiepilogo;

    [Header("Colore dell'ordine in base alla pazienza")]
    [SerializeField] private Color calmo = Color.white;
    [SerializeField] private Color impaziente = new Color(1f, 0.3f, 0.2f);

    // Riscrivere i testi a ogni frame sarebbe uno spreco
    private const float Intervallo = 0.2f;
    private float prossimoAggiornamento;
    private int obiettiviFatti = -1; // -1 = ancora da contare

    private readonly StringBuilder testo = new StringBuilder();

    private void OnEnable() => prossimoAggiornamento = 0f;

    private void Update()
    {
        if (Time.unscaledTime < prossimoAggiornamento) return;
        prossimoAggiornamento = Time.unscaledTime + Intervallo;

        testoStato.text = ScriviStato();
        AggiornaOrdine();
        AggiornaRiepilogo();
    }

    private string ScriviStato()
    {
        testo.Clear();
        testo.Append("Giorno ").Append(giornata.Giorno);
        if (reputazione != null && giornata.Giorno > 0) testo.Append("   ").Append(Reputazione.Scrivi(reputazione.Stelle)).Append(" stelle");
        testo.Append('\n');

        if (giornata.StatoAttuale == GestoreGiornata.Stato.Chiuso)
        {
            if (giornata.Giorno == 0) return ScriviStatoGiornoZero();

            testo.Append("Chiuso: apri dalla porta d'ingresso\n[B] Arreda il locale   (arredamento ").Append(Arredamento.Punteggio()).Append(", pulizia ").Append(Pulizia.Punteggio()).Append(")");
            if (traguardi != null && traguardi.Prossimo != null) testo.Append("\nTraguardo: ").Append(traguardi.Prossimo);
            if (Girarrosto.QualcunoAcceso) testo.Append("\nIl girarrosto è acceso: ricordati di spegnerlo");
            return testo.ToString();
        }

        int minuti = Mathf.FloorToInt(giornata.Ora * 60f);
        minuti -= minuti % 5; // L'orologio avanza di 5 minuti alla volta
        testo.Append((minuti / 60).ToString("00")).Append(':').Append((minuti % 60).ToString("00"));

        if (giornata.StatoAttuale == GestoreGiornata.Stato.InChiusura) testo.Append("   In chiusura");
        else if (giornata.OraDiPunta) testo.Append("   Ora di punta!");

        testo.Append("\nIn fila: ").Append(clienti.InFila);
        return testo.ToString();
    }

    private string ScriviStatoGiornoZero()
    {
        testo.Append("Il locale è chiuso per lavori\n[B] Arreda   Al computer: vernici, pavimenti, mobili");
        return testo.ToString();
    }

    /// <summary>Al Giorno 0 lo spazio dell'ordine mostra i lavori da fare.</summary>
    private void MostraObiettivi()
    {
        testo.Clear();
        int fatti = 0;
        List<ObiettiviGiornoZero.Obiettivo> elenco = ObiettiviGiornoZero.Elenco();
        foreach (ObiettiviGiornoZero.Obiettivo o in elenco)
        {
            if (o.fatto) fatti++;
            testo.Append(o.fatto ? "<color=#7CD67C>[x] " : "[  ] ").Append(o.testo).Append(o.fatto ? "</color>\n" : "\n");
        }
        if (fatti == elenco.Count) testo.Append("\nTutto pronto: apri dalla porta d'ingresso!");

        if (fatti > obiettiviFatti && obiettiviFatti >= 0) GestoreSuoni.Riproduci(Suono.ObiettivoFatto);
        obiettiviFatti = fatti;
        testoOrdine.text = testo.ToString();
        testoOrdine.color = Color.white;
    }

    private void AggiornaOrdine()
    {
        if (giornata.Giorno == 0)
        {
            MostraObiettivi();
            return;
        }
        obiettiviFatti = -1;

        Cliente primo = clienti.PrimoDellaFila;
        if (primo == null || primo.StatoAttuale == Cliente.Stato.InFila)
        {
            testoOrdine.text = "";
            return;
        }

        testo.Clear();
        if (primo.StatoAttuale == Cliente.Stato.VuoleOrdinare)
        {
            testo.Append("Un cliente vuole ordinare");
        }
        else
        {
            testo.Append("ORDINE  ").Append(Euro.Formatta(primo.Ordine.Prezzo));
            ScriviPiatti(primo.Ordine);
        }

        testo.Append("\nPazienza ").Append(Mathf.CeilToInt(primo.Pazienza * 100f)).Append('%');
        testoOrdine.text = testo.ToString();
        testoOrdine.color = Color.Lerp(impaziente, calmo, primo.Pazienza * 2f); // Arrossisce sotto il 50%
    }

    /// <summary>Verde ciò che ha già ricevuto. Sotto al kebab ci sono i suoi ingredienti.</summary>
    private void ScriviPiatti(Ordine ordine)
    {
        foreach (Piatto p in ordine.Piatti)
        {
            bool dato = !ordine.Aspetta(p);
            testo.Append('\n').Append(dato ? "<color=#7CD67C>[x] " : "").Append(p.nome).Append(dato ? "</color>" : "");
            if (p.EKebab && !dato) ScriviIngredienti(ordine.Richiesti);
        }
    }

    private void ScriviIngredienti(IReadOnlyList<Ingrediente> ingredienti)
    {
        // Le porzioni doppie sono sempre una dopo l'altra nell'elenco
        for (int i = 0; i < ingredienti.Count; i++)
        {
            int quanti = 1;
            while (i + 1 < ingredienti.Count && ingredienti[i + 1] == ingredienti[i])
            {
                quanti++;
                i++;
            }

            testo.Append("\n   - ").Append(ingredienti[i].nome);
            if (quanti > 1) testo.Append(" x").Append(quanti);
        }
    }

    private void AggiornaRiepilogo()
    {
        RiepilogoGiornata r = giornata.UltimoRiepilogo;
        if (pannelloRiepilogo.activeSelf != (r != null)) pannelloRiepilogo.SetActive(r != null);
        if (r == null) return;

        testo.Clear();
        testo.Append("FINE GIORNO ").Append(r.giorno).Append("\n\n");
        testo.Append("Clienti serviti: ").Append(r.serviti).Append('\n');
        testo.Append("Clienti persi: ").Append(r.persi).Append('\n');
        testo.Append("Incasso: ").Append(Euro.Formatta(r.incasso)).Append('\n');
        testo.Append("Mance: ").Append(Euro.Formatta(r.mance)).Append('\n');
        testo.Append("Spese: ").Append(Euro.Formatta(r.spese));
        if (r.stipendi > 0) testo.Append("  (stipendi ").Append(Euro.Formatta(r.stipendi)).Append(')');
        testo.Append('\n');
        testo.Append("Guadagno: ").Append(Euro.Formatta(r.Guadagno)).Append('\n');
        testo.Append("Soddisfazione: ").Append(r.Soddisfazione).Append("%\n\n");
        testo.Append("[Invio] Continua     [F5] Salva");
        testoRiepilogo.text = testo.ToString();
    }
}
