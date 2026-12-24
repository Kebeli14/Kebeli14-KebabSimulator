using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Quando premi Play controlla che "Prepara scena" sia stato eseguito dopo l'ultimo
/// aggiornamento degli script. Se manca, si offre di farlo invece di avviare un gioco a metà.
/// </summary>
[InitializeOnLoad]
public static class ControlloScena
{
    static ControlloScena()
    {
        EditorApplication.playModeStateChanged += QuandoCambia;
    }

    private static void QuandoCambia(PlayModeStateChange stato)
    {
        if (stato != PlayModeStateChange.ExitingEditMode) return;

        // Nelle scene che non sono del gioco non c'è nulla da controllare
        GestoreSalvataggio gestore = PreparaScena.Trova<GestoreSalvataggio>().FirstOrDefault();
        if (gestore == null || gestore.VersioneScena >= PreparaScena.Versione) return;

        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += Proponi; // Il dialogo va aperto quando Unity ha annullato il Play
    }

    private static void Proponi()
    {
        bool aggiorna = EditorUtility.DisplayDialog("Kebab Simulator",
            "Gli script sono stati aggiornati, ma la scena no.\n\nVuoi eseguire adesso \"Prepara scena\"? Poi premi di nuovo Play.",
            "Aggiorna la scena", "Non ora");
        if (aggiorna) PreparaScena.Esegui();
    }
}
