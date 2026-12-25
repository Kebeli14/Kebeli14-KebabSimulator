using UnityEngine;

/// <summary>Rende ogni cliente diverso: pelle, capelli, vestiti, altezza e corporatura casuali.</summary>
public class AspettoCliente : MonoBehaviour
{
    [Header("Parti da colorare")]
    [SerializeField] private Renderer[] pelle;
    [SerializeField] private Renderer[] avambraccio;
    [SerializeField] private Renderer[] capelli;
    [SerializeField] private Renderer[] maglia;
    [SerializeField] private Renderer[] pantaloni;
    [SerializeField] private Renderer[] scarpe;
    [SerializeField] private Renderer[] occhi;
    [SerializeField] private Renderer[] pupille;
    [SerializeField] private Renderer[] bocca;

    [Header("Acconciature")]
    [SerializeField] private GameObject capelliCorti;
    [SerializeField] private GameObject capelliLunghi;
    [SerializeField] private GameObject berretto;
    [SerializeField] private GameObject barba;

    [Header("Divisa")]
    [Tooltip("Attivo per i dipendenti: maglia e berretto sempre di questo colore.")]
    [SerializeField] private bool divisa;
    [SerializeField] private Color coloreDivisa = Color.white;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private static readonly Color[] toniPelle =
    {
        new Color(0.96f, 0.80f, 0.69f), new Color(0.90f, 0.71f, 0.57f), new Color(0.80f, 0.59f, 0.44f),
        new Color(0.62f, 0.42f, 0.29f), new Color(0.42f, 0.27f, 0.19f)
    };

    private static readonly Color[] toniCapelli =
    {
        new Color(0.07f, 0.05f, 0.04f), new Color(0.20f, 0.12f, 0.07f), new Color(0.38f, 0.23f, 0.12f),
        new Color(0.72f, 0.54f, 0.28f), new Color(0.55f, 0.24f, 0.10f), new Color(0.60f, 0.60f, 0.60f)
    };

    private static readonly Color[] toniPantaloni =
    {
        new Color(0.16f, 0.22f, 0.36f), new Color(0.12f, 0.12f, 0.14f), new Color(0.45f, 0.38f, 0.28f), new Color(0.33f, 0.34f, 0.36f)
    };

    private void Awake() => Scegli();

    /// <summary>Stesso numero, stessa persona: serve ai dipendenti, che tornano ogni giorno.</summary>
    public void Vesti(int seme)
    {
        Random.State prima = Random.state;
        Random.InitState(seme);
        Scegli();
        Random.state = prima;
    }

    private void Scegli()
    {
        Color colorePelle = Scegli(toniPelle);
        Color coloreMaglia = Color.HSVToRGB(Random.value, Random.Range(0.15f, 0.65f), Random.Range(0.35f, 0.85f));
        if (divisa) coloreMaglia = coloreDivisa;

        Colora(pelle, colorePelle);
        Colora(avambraccio, Random.value < 0.5f ? coloreMaglia : colorePelle); // Maniche lunghe o corte
        Colora(capelli, Scegli(toniCapelli));
        Colora(maglia, coloreMaglia);
        Colora(pantaloni, Scegli(toniPantaloni));
        Colora(scarpe, Random.value < 0.5f ? new Color(0.13f, 0.12f, 0.12f) : new Color(0.85f, 0.85f, 0.83f));
        Colora(occhi, new Color(0.95f, 0.95f, 0.93f));
        Colora(pupille, new Color(0.13f, 0.08f, 0.05f));
        Colora(bocca, Color.Lerp(colorePelle, new Color(0.6f, 0.22f, 0.22f), 0.55f));

        int acconciatura = divisa ? 2 : Random.Range(0, 3); // 2 = berretto
        capelliCorti.SetActive(acconciatura == 0);
        capelliLunghi.SetActive(acconciatura == 1);
        berretto.SetActive(acconciatura == 2);
        barba.SetActive(acconciatura != 1 && Random.value < 0.4f);

        float altezza = Random.Range(0.93f, 1.05f);
        float corporatura = altezza * Random.Range(0.95f, 1.15f);
        transform.localScale = new Vector3(corporatura, altezza, corporatura);
    }

    private static Color Scegli(Color[] colori) => colori[Random.Range(0, colori.Length)];

    private static void Colora(Renderer[] parti, Color colore)
    {
        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, colore);
        foreach (Renderer r in parti) r.SetPropertyBlock(blocco);
    }
}
