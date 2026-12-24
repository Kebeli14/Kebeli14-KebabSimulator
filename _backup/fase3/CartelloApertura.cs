using UnityEngine;

/// <summary>Cartello sul muro per aprire e chiudere il locale: rosso chiuso, verde aperto.</summary>
public class CartelloApertura : MonoBehaviour, IInteragibile
{
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private Renderer pannello;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");
    private static readonly Color rosso = new Color(0.75f, 0.12f, 0.1f);
    private static readonly Color giallo = new Color(0.9f, 0.65f, 0.1f);
    private static readonly Color verde = new Color(0.15f, 0.6f, 0.2f);

    private MaterialPropertyBlock blocco;

    private void Awake() => blocco = new MaterialPropertyBlock();

    private void Update()
    {
        Color colore = rosso;
        if (giornata.StatoAttuale == GestoreGiornata.Stato.Aperto) colore = verde;
        else if (giornata.StatoAttuale == GestoreGiornata.Stato.InChiusura) colore = giallo;

        blocco.SetColor(ProprietaColore, colore);
        pannello.SetPropertyBlock(blocco);
    }

    public string Suggerimento(Interazione giocatore)
    {
        switch (giornata.StatoAttuale)
        {
            case GestoreGiornata.Stato.Chiuso: return "Apri il locale (giorno " + giornata.Giorno + ")";
            case GestoreGiornata.Stato.Aperto: return "Chiudi il locale in anticipo";
            default: return null;
        }
    }

    public void Interagisci(Interazione giocatore)
    {
        if (giornata.StatoAttuale == GestoreGiornata.Stato.Chiuso) giornata.Apri();
        else giornata.Chiudi();
    }
}
