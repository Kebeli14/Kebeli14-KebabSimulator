using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scheda del computer in cui si decidono piatti e prezzi.</summary>
public class SchedaMenu : MonoBehaviour
{
    [SerializeField] private Listino listino;
    [SerializeField] private RigaMenu modelloRiga;
    [SerializeField] private Text testoEffetto;
    [SerializeField] private float altezzaRiga = 98f;

    private const float Intervallo = 0.25f;

    private readonly List<RigaMenu> righe = new List<RigaMenu>();
    private float prossimo;

    private void Awake()
    {
        modelloRiga.gameObject.SetActive(false);
        foreach (Piatto p in listino.Piatti)
        {
            RigaMenu riga = Instantiate(modelloRiga, modelloRiga.transform.parent);
            RectTransform rect = (RectTransform)riga.transform;
            rect.anchoredPosition = ((RectTransform)modelloRiga.transform).anchoredPosition - new Vector2(0f, altezzaRiga * righe.Count);
            riga.Prepara(p, listino, () => prossimo = 0f);
            riga.gameObject.SetActive(true);
            righe.Add(riga);
        }
    }

    private void OnEnable() => prossimo = 0f;

    private void Update()
    {
        if (Time.unscaledTime < prossimo) return;
        prossimo = Time.unscaledTime + Intervallo;

        foreach (RigaMenu r in righe) r.Aggiorna();

        // L'attesa tra un cliente e l'altro, letta al contrario: metà attesa = il doppio della gente
        int affluenza = Mathf.RoundToInt((1f / listino.MoltiplicatoreAttesa - 1f) * 100f);
        string effetto = affluenza > 2 ? "Con questi prezzi entra circa il " + affluenza + "% di gente in più."
            : affluenza < -2 ? "Con questi prezzi entra circa il " + -affluenza + "% di gente in meno."
            : "Con questi prezzi entra la gente di sempre.";
        if (listino.Scontento > 0.02f) effetto += " Le recensioni ne risentono.";
        testoEffetto.text = effetto + "\nCon più stelle i clienti accettano prezzi più alti. I prezzi nuovi valgono dal prossimo ordine.";
    }
}
