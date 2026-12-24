using UnityEngine;

/// <summary>Dove può stare un arredo.</summary>
public enum SuperficieArredo { Pavimento, Piano, Parete, Soffitto }

/// <summary>Scheda di un mobile o di una decorazione in vendita.</summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Arredo", fileName = "Arredo")]
public class Arredo : ScriptableObject
{
    [Tooltip("Codice usato nei salvataggi: non cambiarlo dopo averlo scelto.")]
    public string codice;
    public string nome;

    [Tooltip("Immagine nel catalogo del computer.")]
    public Texture2D icona;

    [Tooltip("Prezzo in centesimi.")]
    [Min(0)] public int prezzo = 1000;

    [Tooltip("Quanto abbellisce il locale: alza le mance di chi mangia seduto.")]
    [Min(0)] public int fascino;

    [Tooltip("Stelle di reputazione necessarie per comprarlo.")]
    [Range(0f, 5f)] public float stelleMinime;

    public OggettoPiazzabile prefab;

    [Tooltip("Colori disponibili: il primo è quello di partenza.")]
    public Color[] colori;

    // Rivendendo si recupera il 60%, arrotondato ai 10 centesimi
    private const float QuotaRivendita = 0.6f;

    public int PrezzoRivendita => Mathf.RoundToInt(prezzo * QuotaRivendita / 10f) * 10;
}
