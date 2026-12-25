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
    public List<Prodotto> prodotti = new List<Prodotto>();
    public List<Piatto> piatti = new List<Piatto>();
    public List<Arredo> arredi = new List<Arredo>();
    public List<Finitura> finiture = new List<Finitura>();

    public OggettoRaccoglibile TrovaOggetto(string tipo)
    {
        return string.IsNullOrEmpty(tipo) ? null : oggetti.Find(o => o != null && o.Tipo == tipo);
    }

    public Ingrediente TrovaIngrediente(string codice)
    {
        return ingredienti.Find(i => i != null && i.codice == codice);
    }

    public Arredo TrovaArredo(string codice)
    {
        return string.IsNullOrEmpty(codice) ? null : arredi.Find(a => a != null && a.codice == codice);
    }

    public Finitura TrovaFinitura(string codice)
    {
        return finiture.Find(f => f != null && f.codice == codice);
    }

    public Piatto TrovaPiatto(string codice)
    {
        return piatti.Find(p => p != null && p.codice == codice);
    }

    public Prodotto TrovaProdotto(string codice)
    {
        return prodotti.Find(p => p != null && p.codice == codice);
    }
}
