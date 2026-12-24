using UnityEngine;

/// <summary>Computer del locale: apre il negozio del fornitore.</summary>
public class ComputerOrdini : MonoBehaviour, IInteragibile
{
    [SerializeField] private InterfacciaNegozio negozio;

    public string Suggerimento(Interazione giocatore) => "Ordina la merce al computer";
    public void Interagisci(Interazione giocatore) => negozio.Apri();
}
