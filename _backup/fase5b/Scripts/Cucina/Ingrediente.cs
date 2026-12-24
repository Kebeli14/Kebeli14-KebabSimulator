using UnityEngine;

/// <summary>
/// Scheda di un ingrediente. Per crearne uno nuovo: tasto destro nel Project,
/// Create > Kebab Simulator > Ingrediente, poi aggiungilo al Catalogo.
/// </summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Ingrediente", fileName = "Ingrediente")]
public class Ingrediente : ScriptableObject
{
    [Tooltip("Codice usato nei salvataggi: non cambiarlo dopo averlo scelto.")]
    public string codice;
    public string nome;

    [Tooltip("Solo per la carne: colore e qualità dipendono dalla cottura.")]
    public bool usaCottura;

    [Tooltip("Suono quando viene messo sulla piadina.")]
    public Suono suono;

    [Header("Aspetto dei pezzetti sulla piadina")]
    public Mesh mesh;
    public Material materiale;
    public Vector3 dimensionePezzo = new Vector3(0.05f, 0.01f, 0.05f);
    [Min(1)] public int pezzi = 8;
}
