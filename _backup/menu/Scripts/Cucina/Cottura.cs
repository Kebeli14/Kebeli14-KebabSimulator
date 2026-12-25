using UnityEngine;

/// <summary>
/// Regole di cottura della carne, in un posto solo.
/// 0 = appena esposta, 1 = cottura ideale, 2 = carbonizzata.
/// </summary>
public static class Cottura
{
    public const float Ideale = 1f;
    public const float Massima = 2f;

    private const float SogliaCotta = 0.7f;
    private const float SogliaBruciata = 1.6f;

    private static readonly Color coloreCruda = new Color(0.80f, 0.42f, 0.38f);
    private static readonly Color coloreCotta = new Color(0.45f, 0.21f, 0.09f);
    private static readonly Color coloreBruciata = new Color(0.07f, 0.05f, 0.04f);

    public static bool ECruda(float cottura) => cottura < SogliaCotta;
    public static bool EBruciata(float cottura) => cottura >= SogliaBruciata;

    public static string Descrivi(float cottura)
    {
        if (ECruda(cottura)) return "cruda";
        return EBruciata(cottura) ? "bruciata" : "ben cotta";
    }

    public static Color Colore(float cottura)
    {
        return cottura < Ideale
            ? Color.Lerp(coloreCruda, coloreCotta, cottura)
            : Color.Lerp(coloreCotta, coloreBruciata, cottura - Ideale);
    }
}
