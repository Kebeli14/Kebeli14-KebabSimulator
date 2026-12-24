using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Una merce nel catalogo del computer: immagine, prezzo, scorta e pulsanti per la quantità.</summary>
public class CartaProdotto : MonoBehaviour
{
    [SerializeField] private RawImage immagine;
    [SerializeField] private Text testoNome;
    [SerializeField] private Text testoPrezzo;
    [SerializeField] private Text testoScorta;
    [SerializeField] private Text testoQuantita;
    [SerializeField] private Button bottoneMeno;
    [SerializeField] private Button bottonePiu;

    private static readonly Color finita = new Color(1f, 0.45f, 0.35f);
    private static readonly Color normale = new Color(0.75f, 0.78f, 0.8f);

    public Prodotto Prodotto { get; private set; }

    /// <summary>cambia riceve il prodotto e +1 o -1.</summary>
    public void Prepara(Prodotto prodotto, Action<Prodotto, int> cambia)
    {
        Prodotto = prodotto;
        immagine.texture = prodotto.icona;
        immagine.enabled = prodotto.icona != null;
        testoNome.text = prodotto.nome;
        testoPrezzo.text = Euro.Formatta(prodotto.prezzo) + "  /  " + prodotto.quantitaPerScatola + " " + prodotto.unita;
        bottoneMeno.onClick.AddListener(() => cambia(prodotto, -1));
        bottonePiu.onClick.AddListener(() => cambia(prodotto, 1));
    }

    public void Aggiorna(int nelCarrello, int disponibili, int scatoleInArrivo)
    {
        testoQuantita.text = nelCarrello.ToString();
        testoScorta.text = (disponibili == 0 ? "Finito" : "Hai " + disponibili)
            + (scatoleInArrivo > 0 ? "  (+" + scatoleInArrivo * Prodotto.quantitaPerScatola + " in arrivo)" : "");
        testoScorta.color = disponibili == 0 ? finita : normale;
    }
}
