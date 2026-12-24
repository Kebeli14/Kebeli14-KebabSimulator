using System.Globalization;

/// <summary>
/// I soldi sono sempre numeri interi di centesimi, per evitare errori di arrotondamento.
/// Qui si trasformano in testo.
/// </summary>
public static class Euro
{
    private static readonly NumberFormatInfo formato = new NumberFormatInfo
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "."
    };

    public static string Formatta(int centesimi)
    {
        string cifra = (System.Math.Abs(centesimi) / 100m).ToString("#,0.00", formato);
        return (centesimi < 0 ? "-€ " : "€ ") + cifra;
    }
}
