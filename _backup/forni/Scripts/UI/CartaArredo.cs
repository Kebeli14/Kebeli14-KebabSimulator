using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Un arredo o una finitura nel catalogo del computer.</summary>
public class CartaArredo : MonoBehaviour
{
    [SerializeField] private RawImage immagine;
    [SerializeField] private Text testoNome;
    [SerializeField] private Text testoPrezzo;
    [SerializeField] private Button bottonePiazza;

    private int prezzo;
    private float stelleMinime;
    private string prezzoNormale;

    /// <summary>prezzoMinimo decide quando il pulsante si spegne per mancanza di soldi.</summary>
    public void Prepara(Texture2D icona, string nome, string testoDelPrezzo, int prezzoMinimo, float stelle, Action scelta)
    {
        prezzo = prezzoMinimo;
        stelleMinime = stelle;
        prezzoNormale = testoDelPrezzo;
        immagine.texture = icona;
        immagine.enabled = icona != null;
        testoNome.text = nome;
        testoPrezzo.text = testoDelPrezzo;
        bottonePiazza.onClick.AddListener(() => scelta());
    }

    public void Aggiorna(Portafoglio portafoglio, float stelleLocale)
    {
        bool sbloccato = stelleLocale >= stelleMinime;
        testoPrezzo.text = sbloccato ? prezzoNormale : "Servono " + Reputazione.Scrivi(stelleMinime) + " stelle";
        bottonePiazza.interactable = sbloccato && portafoglio.PuoSpendere(prezzo);
    }
}
