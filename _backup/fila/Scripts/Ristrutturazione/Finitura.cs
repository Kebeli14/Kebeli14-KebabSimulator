using UnityEngine;

public enum TipoSuperficie { Muro, Pavimento }

/// <summary>Vernice, piastrella o parquet con cui si rinnova una superficie.</summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Finitura", fileName = "Finitura")]
public class Finitura : ScriptableObject
{
    [Tooltip("Codice usato nei salvataggi: non cambiarlo dopo averlo scelto.")]
    public string codice;
    public string nome;
    public TipoSuperficie tipo;
    public Texture2D icona;
    public Material materiale;

    [Tooltip("Quanti metri copre la texture prima di ripetersi.")]
    [Min(0.1f)] public float metriPerRipetizione = 1f;

    [Tooltip("Prezzo al metro quadro, in centesimi.")]
    [Min(0)] public int prezzoAlMetro = 60;

    [Tooltip("Attivo per muri e pavimenti rovinati: non si vendono e contano come da rifare.")]
    public bool rovinata;
}
