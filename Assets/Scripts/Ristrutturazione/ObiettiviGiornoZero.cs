using System.Collections.Generic;

/// <summary>
/// Lavori da finire prima della prima apertura. Ogni obiettivo si ricava dallo stato
/// del locale, quindi funziona anche dopo aver ricaricato una partita a metà.
/// </summary>
public static class ObiettiviGiornoZero
{
    public struct Obiettivo
    {
        public string testo;
        public bool fatto;
    }

    private const int MuriRichiesti = 2;
    private const int SedieRichieste = 2;
    private const float AreaMinimaMuro = 25f; // Le strisce sopra e sotto le vetrine non contano

    public static List<Obiettivo> Elenco()
    {
        int rifiuti = Pulizia.RifiutiPresenti;
        int macchie = GestoreSporco.MacchieTotali;

        int muri = 0;
        bool pavimento = false;
        foreach (SuperficieRinnovabile s in SuperficieRinnovabile.Tutte)
        {
            if (s.Finitura == null || s.Finitura.rovinata) continue;
            if (s.Tipo == TipoSuperficie.Pavimento) pavimento = true;
            else if (s.Area >= AreaMinimaMuro) muri++;
        }

        int tavoli = 0;
        int sedie = 0;
        foreach (OggettoPiazzabile o in OggettoPiazzabile.Tutti)
        {
            if (o.Arredo == null) continue;
            if (o.Arredo.codice.StartsWith("tavolo")) tavoli++;
            else if (o.Arredo.codice == "sedia") sedie++;
        }

        return new List<Obiettivo>
        {
            Nuovo(rifiuti == 0, "Butta i rifiuti nel cestino" + (rifiuti > 0 ? " (ne restano " + rifiuti + ")" : "")),
            Nuovo(macchie == 0, "Pulisci le macchie" + (macchie > 0 ? " (ne restano " + macchie + ")" : "")),
            Nuovo(muri >= MuriRichiesti, "Dipingi due muri (" + System.Math.Min(muri, MuriRichiesti) + "/" + MuriRichiesti + ")"),
            Nuovo(pavimento, "Rifai il pavimento"),
            Nuovo(tavoli >= 1 && sedie >= SedieRichieste, "Compra un tavolo e due sedie")
        };
    }

    private static Obiettivo Nuovo(bool fatto, string testo) => new Obiettivo { fatto = fatto, testo = testo };

    public static bool TuttiFatti() => Elenco().TrueForAll(o => o.fatto);
}
