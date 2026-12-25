using UnityEngine;

/// <summary>Scheda di qualcosa che si vende: kebab, pizza, patatine, bibita.</summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Piatto", fileName = "Piatto")]
public class Piatto : ScriptableObject
{
    public const string CodiceKebab = "kebab";

    [Tooltip("Codice usato nei salvataggi: non cambiarlo dopo averlo scelto.")]
    public string codice;
    public string nome;

    [Tooltip("Prezzo che i clienti trovano giusto, in centesimi.")]
    [Min(10)] public int prezzoConsigliato = 300;

    [Tooltip("Attivo per i piatti unici: ogni cliente ne ordina uno solo.")]
    public bool principale;

    [Tooltip("Quanto spesso viene ordinato, a prezzo giusto.")]
    [Range(0f, 1f)] public float richiesta = 0.4f;

    [Header("Preparazione (vuoto per il kebab)")]
    [Tooltip("Merce da cui si ricava.")]
    public Prodotto prodotto;
    public OggettoRaccoglibile prefab;

    [Tooltip("Mobile che la contiene, da scrivere quando manca.")]
    public string mobile;

    [Tooltip("Secondi nel forno elettrico. 0 = è già pronto.")]
    [Min(0f)] public float secondiCottura;

    public bool EKebab => codice == CodiceKebab;
    public bool InForno => secondiCottura > 0f;
}
