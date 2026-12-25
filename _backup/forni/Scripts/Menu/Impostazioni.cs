using UnityEngine;

/// <summary>Scelte del giocatore. Restano memorizzate sul computer, fuori dal salvataggio della partita.</summary>
public static class Impostazioni
{
    public const int VolumeMassimo = 10;
    public const int SensibilitaMassima = 30; // 10 = 100%

    private static readonly string[] nomiGrafica = { "Bassa", "Media", "Alta" };

    /// <summary>Da 0 a 10.</summary>
    public static int Volume
    {
        get => Leggi("volume", VolumeMassimo, 0, VolumeMassimo);
        set => PlayerPrefs.SetInt("volume", Mathf.Clamp(value, 0, VolumeMassimo));
    }

    /// <summary>In decimi: 10 lascia la velocità scelta nell'Inspector del giocatore.</summary>
    public static int Sensibilita
    {
        get => Leggi("sensibilita", 10, 1, SensibilitaMassima);
        set => PlayerPrefs.SetInt("sensibilita", Mathf.Clamp(value, 1, SensibilitaMassima));
    }

    public static bool SchermoIntero
    {
        get => Leggi("schermoIntero", 1, 0, 1) == 1;
        set => PlayerPrefs.SetInt("schermoIntero", value ? 1 : 0);
    }

    /// <summary>0 bassa, 1 media, 2 alta.</summary>
    public static int Grafica
    {
        get => Leggi("grafica", 2, 0, 2);
        set => PlayerPrefs.SetInt("grafica", Mathf.Clamp(value, 0, 2));
    }

    public static string NomeGrafica => nomiGrafica[Grafica];

    private static int Leggi(string nome, int normale, int minimo, int massimo)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(nome, normale), minimo, massimo);
    }

    // ---------- Applicare ----------

    public static void ApplicaVolume() => AudioListener.volume = Volume / (float)VolumeMassimo;

    /// <summary>Meno ombre e bordi meno lisci alleggeriscono il lavoro della scheda video.</summary>
    public static void ApplicaGrafica(Light sole, Camera[] telecamere)
    {
        int livello = Grafica;
        if (sole != null) sole.shadows = livello == 2 ? LightShadows.Soft : livello == 1 ? LightShadows.Hard : LightShadows.None;
        foreach (Camera c in telecamere)
        {
            if (c != null) c.allowMSAA = livello > 0;
        }
    }

    /// <summary>Vale solo nel gioco finito: nell'editor la finestra la decide Unity.</summary>
    public static void ApplicaSchermo()
    {
#if !UNITY_EDITOR
        QualitySettings.vSyncCount = 1; // Non disegna più immagini di quante ne mostri il monitor
        int largo = Display.main.systemWidth;
        int alto = Display.main.systemHeight;
        if (SchermoIntero)
        {
            // Con la grafica bassa si disegna a tre quarti della risoluzione
            float scala = Grafica == 0 ? 0.75f : 1f;
            Screen.SetResolution(Mathf.RoundToInt(largo * scala), Mathf.RoundToInt(alto * scala), FullScreenMode.FullScreenWindow);
        }
        else
        {
            Screen.SetResolution(Mathf.RoundToInt(largo * 0.75f), Mathf.RoundToInt(alto * 0.75f), FullScreenMode.Windowed);
        }
#endif
    }
}
