/// <summary>Numeri raccolti durante una giornata, mostrati alla chiusura.</summary>
public class RiepilogoGiornata
{
    public int giorno;
    public int serviti;
    public int persi;
    public int incasso;
    public int mance;
    public float sommaPunteggi;

    /// <summary>Qualità media da 0 a 100. I clienti persi valgono zero.</summary>
    public int Soddisfazione
    {
        get
        {
            int totale = serviti + persi;
            return totale == 0 ? 0 : (int)System.Math.Round(sommaPunteggi / totale * 100f);
        }
    }
}
