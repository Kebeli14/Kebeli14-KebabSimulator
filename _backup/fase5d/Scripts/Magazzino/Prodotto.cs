using UnityEngine;

/// <summary>
/// Scheda di una merce che si ordina al computer e arriva in scatola.
/// Per crearne una nuova: Create > Kebab Simulator > Prodotto, poi aggiungila al Catalogo.
/// </summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Prodotto", fileName = "Prodotto")]
public class Prodotto : ScriptableObject
{
    [Tooltip("Codice usato nei salvataggi: non cambiarlo dopo averlo scelto.")]
    public string codice;
    public string nome;

    [Tooltip("Immagine nel catalogo del computer.")]
    public Texture2D icona;

    [Tooltip("Come si contano: porzioni, pezzi, fogli...")]
    public string unita = "porzioni";

    [Tooltip("Prezzo di una scatola, in centesimi.")]
    [Min(0)] public int prezzo = 500;

    [Min(1)] public int quantitaPerScatola = 20;

    [Tooltip("Colore del nastro sulla scatola, per riconoscerla da lontano.")]
    public Color colore = Color.white;
}
