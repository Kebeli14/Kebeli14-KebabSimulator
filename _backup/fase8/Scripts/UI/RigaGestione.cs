using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Una riga della scheda Gestione: un dipendente o un'espansione, con il suo pulsante.</summary>
public class RigaGestione : MonoBehaviour
{
    [SerializeField] private Text testoNome;
    [SerializeField] private Text testoDettagli;
    [SerializeField] private Button bottone;
    [SerializeField] private Text testoBottone;

    public void Prepara(Action premuto) => bottone.onClick.AddListener(() => premuto());

    public void Aggiorna(string nome, string dettagli, string scritta, bool attivo)
    {
        testoNome.text = nome;
        testoDettagli.text = dettagli;
        testoBottone.text = scritta;
        bottone.interactable = attivo;
    }
}
