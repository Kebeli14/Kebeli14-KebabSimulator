using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Elenco di tutto ciò che un salvataggio può dover ricreare.
/// Ogni nuovo ingrediente o prefab raccoglibile va aggiunto qui.
/// </summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Catalogo", fileName = "Catalogo")]
public class Catalogo : ScriptableObject
{
    public List<OggettoRaccoglibile> oggetti = new List<OggettoRaccoglibile>();
    public List<Ingrediente> ingredienti = new List<Ingrediente>();

    public OggettoRaccoglibile TrovaOggetto(string tipo)
    {
        return string.IsNullOrEmpty(tipo) ? null : oggetti.Find(o => o != null && o.Tipo == tipo);
    }

    public Ingrediente TrovaIngrediente(string codice)
    {
        return ingredienti.Find(i => i != null && i.codice == codice);
    }
}
