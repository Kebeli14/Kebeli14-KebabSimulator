using UnityEngine;
using UnityEngine.UI;

/// <summary>Soldi in alto a destra. La cifra scorre fino al valore nuovo: verde se incassi, rossa se spendi.</summary>
public class InterfacciaSoldi : MonoBehaviour
{
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private Text testo;
    [SerializeField] private RectTransform moneta;

    [Header("Colori")]
    [SerializeField] private Color normale = Color.white;
    [SerializeField] private Color incasso = new Color(0.5f, 1f, 0.5f);
    [SerializeField] private Color spesa = new Color(1f, 0.5f, 0.42f);

    [Tooltip("Secondi per arrivare alla cifra nuova.")]
    [SerializeField, Min(0.05f)] private float durata = 0.6f;

    private int obiettivo;
    private int partenza;
    private int scritto = int.MinValue;
    private float avanzamento = 1f;

    private void Start()
    {
        obiettivo = partenza = portafoglio.Centesimi;
        Scrivi(obiettivo);
    }

    private void Update()
    {
        if (portafoglio.Centesimi != obiettivo)
        {
            partenza = scritto;
            obiettivo = portafoglio.Centesimi;
            avanzamento = 0f;
        }
        if (avanzamento >= 1f) return;

        avanzamento = Mathf.Min(1f, avanzamento + Time.unscaledDeltaTime / durata);
        Scrivi(Mathf.RoundToInt(Mathf.Lerp(partenza, obiettivo, avanzamento)));
        testo.color = Color.Lerp(obiettivo >= partenza ? incasso : spesa, normale, avanzamento * avanzamento);
        moneta.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(avanzamento * Mathf.PI)); // Un saltello
    }

    private void Scrivi(int centesimi)
    {
        if (centesimi == scritto) return;
        scritto = centesimi;
        testo.text = Euro.Formatta(centesimi);
    }
}
