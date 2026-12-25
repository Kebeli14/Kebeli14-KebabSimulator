using UnityEngine;

/// <summary>Quanto è pulito il locale, da 0 a 100. Le mance di chi mangia seduto ne dipendono.</summary>
public static class Pulizia
{
    public const int Massimo = 100;

    private const float PesoMacchia = 7f;
    private const float PesoRifiuto = 5f;

    public static int RifiutiPresenti
    {
        get
        {
            int quanti = 0;
            foreach (OggettoRaccoglibile o in OggettoRaccoglibile.Tutti)
            {
                if (o.ERifiuto) quanti++;
            }
            return quanti;
        }
    }

    public static int Punteggio()
    {
        float sporco = GestoreSporco.MacchieTotali * PesoMacchia + RifiutiPresenti * PesoRifiuto;
        return Mathf.Clamp(Mathf.RoundToInt(Massimo - sporco), 0, Massimo);
    }
}
