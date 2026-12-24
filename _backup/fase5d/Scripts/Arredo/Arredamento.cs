using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quanto è bello il locale, da 0 a 100. Conta il fascino di ogni arredo comprato,
/// ma i doppioni valgono sempre meno: dieci piante uguali non bastano.
/// </summary>
public static class Arredamento
{
    public const int Massimo = 100;

    // Ogni copia in più vale la metà della precedente
    private const float ValoreDoppioni = 0.5f;

    public static int Punteggio()
    {
        Dictionary<Arredo, int> copie = new Dictionary<Arredo, int>();
        float totale = 0f;

        foreach (OggettoPiazzabile o in OggettoPiazzabile.Tutti)
        {
            if (o.Arredo == null) continue;
            copie.TryGetValue(o.Arredo, out int prima);
            totale += o.Arredo.fascino * Mathf.Pow(ValoreDoppioni, prima);
            copie[o.Arredo] = prima + 1;
        }

        return Mathf.Clamp(Mathf.RoundToInt(totale), 0, Massimo);
    }
}
