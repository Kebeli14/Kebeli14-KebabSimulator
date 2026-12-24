using UnityEngine;

/// <summary>Pila da cui si prende una piadina nuova a mani vuote.</summary>
public class PilaPiadine : MonoBehaviour, IInteragibile
{
    [SerializeField] private OggettoRaccoglibile prefabPiadina;

    public string Suggerimento(Interazione giocatore)
    {
        return giocatore.HaOggettoInMano || prefabPiadina == null ? null : "Prendi una piadina";
    }

    public void Interagisci(Interazione giocatore)
    {
        OggettoRaccoglibile nuova = Instantiate(prefabPiadina, transform.position, Quaternion.identity);
        nuova.name = prefabPiadina.name; // Toglie "(Clone)"
        giocatore.Prendi(nuova);
    }
}
