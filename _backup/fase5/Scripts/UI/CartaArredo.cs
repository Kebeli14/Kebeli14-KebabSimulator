using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Un arredo in vendita nella schermata del computer.</summary>
public class CartaArredo : MonoBehaviour
{
    [SerializeField] private Text testoNome;
    [SerializeField] private Text testoPrezzo;
    [SerializeField] private Button bottonePiazza;

    private int prezzo;

    public void Prepara(Arredo arredo, Action<Arredo> piazza)
    {
        prezzo = arredo.prezzo;
        testoNome.text = arredo.nome;
        testoPrezzo.text = Euro.Formatta(arredo.prezzo);
        bottonePiazza.onClick.AddListener(() => piazza(arredo));
    }

    public void Aggiorna(Portafoglio portafoglio) => bottonePiazza.interactable = portafoglio.PuoSpendere(prezzo);
}
