using UnityEngine;

/// <summary>Manopola sul davanti del girarrosto: accende e spegne le resistenze.</summary>
public class InterruttoreGirarrosto : MonoBehaviour, IInteragibile
{
    [SerializeField] private Girarrosto girarrosto;

    public string Suggerimento(Interazione giocatore) => girarrosto.Acceso ? "Spegni il girarrosto" : "Accendi il girarrosto";
    public void Interagisci(Interazione giocatore) => girarrosto.Commuta();
}
