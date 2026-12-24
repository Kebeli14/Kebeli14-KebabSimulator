using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Una riga del negozio: prodotto, prezzo, scorta e pulsanti per la quantità.</summary>
public class RigaNegozio : MonoBehaviour
{
    [SerializeField] private Text testoNome;
    [SerializeField] private Text testoPrezzo;
    [SerializeField] private Text testoScorta;
    [SerializeField] private Text testoQuantita;
    [SerializeField] private Button bottoneMeno;
    [SerializeField] private Button bottonePiu;

    public Prodotto Prodotto { get; private set; }

    /// <summary>cambia riceve il prodotto e +1 o -1.</summary>
    public void Prepara(Prodotto prodotto, Action<Prodotto, int> cambia)
    {
        Prodotto = prodotto;
        testoNome.text = prodotto.nome + "  (" + prodotto.quantitaPerScatola + " " + prodotto.unita + ")";
        testoPrezzo.text = Euro.Formatta(prodotto.prezzo);
        bottoneMeno.onClick.AddListener(() => cambia(prodotto, -1));
        bottonePiu.onClick.AddListener(() => cambia(prodotto, 1));
    }

    public void Aggiorna(int nelCarrello, int disponibili, int scatoleInArrivo)
    {
        testoQuantita.text = nelCarrello.ToString();
        testoScorta.text = "Hai " + disponibili + (scatoleInArrivo > 0 ? "  (+" + scatoleInArrivo * Prodotto.quantitaPerScatola + ")" : "");
        testoScorta.color = disponibili == 0 ? new Color(1f, 0.45f, 0.35f) : Color.white;
    }
}
