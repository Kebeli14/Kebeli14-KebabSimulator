using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Una riga delle impostazioni: un valore con un pulsante per abbassarlo e uno per alzarlo.</summary>
public class RigaImpostazione : MonoBehaviour
{
    [SerializeField] private Text testoValore;
    [SerializeField] private Button meno;
    [SerializeField] private Button piu;

    private Func<string> valore;

    /// <summary>cambia riceve -1 oppure 1.</summary>
    public void Prepara(Func<string> leggi, Action<int> cambia)
    {
        valore = leggi;
        meno.onClick.AddListener(() => Cambia(cambia, -1));
        piu.onClick.AddListener(() => Cambia(cambia, 1));
        Aggiorna();
    }

    private void Cambia(Action<int> cambia, int verso)
    {
        cambia(verso);
        Aggiorna();
    }

    private void Aggiorna() => testoValore.text = valore();
}
