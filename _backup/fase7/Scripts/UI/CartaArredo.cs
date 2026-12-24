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

    /// <summary>prezzoMinimo decide quando il pulsante si spegne per mancanza di soldi.</summary>
    public void Prepara(Texture2D icona, string nome, string testoDelPrezzo, int prezzoMinimo, Action scelta)
    {
        prezzo = prezzoMinimo;
        immagine.texture = icona;
        immagine.enabled = icona != null;
        testoNome.text = nome;
        testoPrezzo.text = testoDelPrezzo;
        bottonePiazza.onClick.AddListener(() => scelta());
    }

    public void Aggiorna(Portafoglio portafoglio) => bottonePiazza.interactable = portafoglio.PuoSpendere(prezzo);
}
