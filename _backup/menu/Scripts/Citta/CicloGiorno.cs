using UnityEngine;

/// <summary>Segue l'orologio del locale: il sole cala, arriva il tramonto e di sera si accendono i lampioni.</summary>
public class CicloGiorno : MonoBehaviour
{
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private Light sole;
    [SerializeField] private Light[] lampioni;
    [SerializeField] private Renderer[] globi;

    [SerializeField] private float oraAccensione = 18.7f;

    // Una riga per ora: altezza del sole in gradi, forza della luce, luce ambiente
    private static readonly float[,] tabella =
    {
        { 11f, 52f, 1f, 1f },
        { 16f, 42f, 1f, 1f },
        { 18f, 16f, 0.7f, 0.8f },
        { 19.5f, 3f, 0.25f, 0.5f },
        { 21f, -7f, 0.03f, 0.32f },
        { 23f, -12f, 0f, 0.28f }
    };

    private static readonly Color luceGiorno = new Color(1f, 0.96f, 0.9f);
    private static readonly Color luceTramonto = new Color(1f, 0.6f, 0.32f);
    private static readonly Color globoSpento = new Color(0.75f, 0.74f, 0.7f);
    private static readonly Color globoAcceso = new Color(1f, 0.9f, 0.62f);
    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private const float OrePerSecondo = 6f; // Quanto in fretta torna mattina quando si riapre
    private const float PassoCielo = 0.15f; // Ricalcolare la luce del cielo costa: solo ogni tanto

    private float oraMostrata;
    private float oraCielo = -1f;
    private float forzaPiena;
    private float direzione;
    private bool accesi;
    private MaterialPropertyBlock blocco;

    private void Awake()
    {
        blocco = new MaterialPropertyBlock();
        forzaPiena = sole.intensity;
        direzione = sole.transform.eulerAngles.y;
        RenderSettings.sun = sole;
    }

    private void Start()
    {
        oraMostrata = giornata.Ora;
        Accendi(oraMostrata >= oraAccensione);
        Applica();
    }

    private void Update()
    {
        if (Mathf.Approximately(oraMostrata, giornata.Ora)) return;
        oraMostrata = Mathf.MoveTowards(oraMostrata, giornata.Ora, OrePerSecondo * Time.deltaTime);
        Applica();
        if (accesi != oraMostrata >= oraAccensione) Accendi(!accesi);
    }

    private void Applica()
    {
        float altezza = Leggi(1);
        sole.transform.rotation = Quaternion.Euler(altezza, direzione, 0f);
        sole.intensity = forzaPiena * Leggi(2);
        sole.color = Color.Lerp(luceTramonto, luceGiorno, Mathf.InverseLerp(4f, 32f, altezza));
        RenderSettings.ambientIntensity = Leggi(3);

        if (Mathf.Abs(oraMostrata - oraCielo) < PassoCielo) return;
        oraCielo = oraMostrata;
        DynamicGI.UpdateEnvironment();
    }

    private float Leggi(int colonna)
    {
        int righe = tabella.GetLength(0);
        for (int i = 0; i < righe - 1; i++)
        {
            if (oraMostrata > tabella[i + 1, 0]) continue;
            float t = Mathf.InverseLerp(tabella[i, 0], tabella[i + 1, 0], oraMostrata);
            return Mathf.Lerp(tabella[i, colonna], tabella[i + 1, colonna], t);
        }
        return tabella[righe - 1, colonna];
    }

    private void Accendi(bool si)
    {
        accesi = si;
        foreach (Light l in lampioni) l.enabled = si;
        blocco.SetColor(ProprietaColore, si ? globoAcceso : globoSpento);
        foreach (Renderer r in globi) r.SetPropertyBlock(blocco);
    }
}
