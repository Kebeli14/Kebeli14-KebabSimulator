using UnityEngine;

/// <summary>Pila da cui si prende una piadina nuova a mani vuote.</summary>
public class PilaPiadine : Postazione
{
    [Header("Piadina")]
    [SerializeField] private OggettoRaccoglibile prefabPiadina;

    public OggettoRaccoglibile PrefabPiadina => prefabPiadina;

    protected override string Azione(Interazione giocatore)
    {
        return giocatore.HaOggettoInMano || prefabPiadina == null ? null : "Prendi una piadina";
    }

    protected override void Esegui(Interazione giocatore)
    {
        OggettoRaccoglibile nuova = Instantiate(prefabPiadina, transform.position, Quaternion.identity);
        nuova.name = prefabPiadina.name; // Toglie "(Clone)"
        giocatore.Prendi(nuova);
        GestoreSuoni.Riproduci(Suono.Piadina, transform.position);
    }
}
