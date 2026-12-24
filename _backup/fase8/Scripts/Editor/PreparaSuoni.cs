using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che si occupa dell'audio. Per cambiare un suono basta sostituire
/// il file in Assets/Suoni tenendo lo stesso nome; per aggiungere varianti si usa _2, _3...
/// </summary>
public static class PreparaSuoni
{
    private const string Cartella = "Assets/Suoni";
    private const string PercorsoLibreria = "Assets/Dati/Suoni.asset";

    public static void Esegui(Catalogo catalogo)
    {
        LibreriaSuoni libreria = AssetDatabase.LoadAssetAtPath<LibreriaSuoni>(PercorsoLibreria);
        if (libreria == null)
        {
            libreria = ScriptableObject.CreateInstance<LibreriaSuoni>();
            AssetDatabase.CreateAsset(libreria, PercorsoLibreria);
        }

        Collega(libreria, Suono.Passo, "passo", 0.35f, 0.08f);
        Collega(libreria, Suono.PassoCliente, "passo", 0.4f, 0.1f);
        Collega(libreria, Suono.Campanello, "campanello", 0.7f, 0.01f);
        Collega(libreria, Suono.PortaApri, "porta_apri", 0.6f, 0.04f);
        Collega(libreria, Suono.PortaChiudi, "porta_chiudi", 0.7f, 0.04f);

        Collega(libreria, Suono.Carne, "carne", 0.8f, 0.06f);
        Collega(libreria, Suono.SalsaBianca, "salsa_bianca", 0.6f, 0.06f);
        Collega(libreria, Suono.SalsaPiccante, "salsa_piccante", 0.6f, 0.06f);
        Collega(libreria, Suono.Insalata, "insalata", 0.8f, 0.08f);
        Collega(libreria, Suono.Pomodoro, "pomodoro", 0.8f, 0.08f);
        Collega(libreria, Suono.Cipolla, "cipolla", 1f, 0.08f);
        Collega(libreria, Suono.Piadina, "piadina", 0.8f, 0.08f);
        Collega(libreria, Suono.Carta, "carta", 0.8f, 0.06f);
        Collega(libreria, Suono.Sfrigolio, "sfrigolio", 0.35f, 0f);
        Collega(libreria, Suono.Riempi, "riempi", 0.7f, 0.06f);

        Collega(libreria, Suono.Raccogli, "raccogli", 0.6f, 0.08f);
        Collega(libreria, Suono.Posa, "posa", 0.7f, 0.08f);
        Collega(libreria, Suono.Scatola, "scatola", 0.8f, 0.08f);
        Collega(libreria, Suono.Cestino, "cestino", 0.7f, 0.06f);
        Collega(libreria, Suono.PiazzaMobile, "piazza", 0.8f, 0.06f);
        Collega(libreria, Suono.RuotaMobile, "ruota", 0.6f, 0.05f);

        Collega(libreria, Suono.VoceOrdina, "voce_ordina", 0.4f, 0.03f);
        Collega(libreria, Suono.VoceFelice, "voce_felice", 0.4f, 0.03f);
        Collega(libreria, Suono.VoceArrabbiata, "voce_arrabbiata", 0.45f, 0.03f);

        Collega(libreria, Suono.Cassa, "cassa", 0.6f, 0.01f);
        Collega(libreria, Suono.Monete, "monete", 0.6f, 0.05f);
        Collega(libreria, Suono.OrdineInviato, "ordine_inviato", 0.6f, 0f);
        Collega(libreria, Suono.Consegna, "consegna", 0.5f, 0f);
        Collega(libreria, Suono.Apertura, "apertura", 0.6f, 0f);
        Collega(libreria, Suono.FineGiornata, "fine_giornata", 0.6f, 0f);
        Collega(libreria, Suono.Errore, "errore", 0.35f, 0f);
        Collega(libreria, Suono.Click, "click", 0.5f, 0.03f);
        Collega(libreria, Suono.Citta, "citta", 0.12f, 0f);
        Collega(libreria, Suono.Motore, "motore", 0.45f, 0f);
        Collega(libreria, Suono.Strofina, "strofina", 0.7f, 0.08f);
        Collega(libreria, Suono.Pulito, "pulito", 0.5f, 0.03f);
        Collega(libreria, Suono.Rullo, "rullo", 0.7f, 0.06f);
        Collega(libreria, Suono.Sacco, "sacco", 0.8f, 0.08f);
        Collega(libreria, Suono.ObiettivoFatto, "obiettivo", 0.6f, 0f);
        EditorUtility.SetDirty(libreria);

        AssegnaAgliIngredienti(catalogo);
        PreparaGestore(libreria);
    }

    /// <summary>I file si riaggiornano sempre; volume e variazione solo la prima volta, così le tue modifiche restano.</summary>
    private static void Collega(LibreriaSuoni libreria, Suono suono, string nome, float volume, float variazione)
    {
        List<AudioClip> clip = new List<AudioClip>();
        for (int i = 1; ; i++)
        {
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Cartella}/{nome}_{i}.wav");
            if (c == null) break;
            clip.Add(c);
        }

        if (clip.Count == 0) Debug.LogWarning($"Prepara scena: manca il suono {Cartella}/{nome}_1.wav");

        LibreriaSuoni.Voce voce = libreria.Trova(suono);
        if (voce == null)
        {
            voce = new LibreriaSuoni.Voce { suono = suono, volume = volume, variazione = variazione };
            libreria.voci.Add(voce);
        }
        if (clip.Count > 0) voce.clip = clip.ToArray();
    }

    private static void AssegnaAgliIngredienti(Catalogo catalogo)
    {
        Dictionary<string, Suono> suoni = new Dictionary<string, Suono>
        {
            { "carne", Suono.Carne }, { "insalata", Suono.Insalata }, { "pomodoro", Suono.Pomodoro },
            { "cipolla", Suono.Cipolla }, { "salsa_bianca", Suono.SalsaBianca }, { "salsa_piccante", Suono.SalsaPiccante }
        };

        foreach (Ingrediente i in catalogo.ingredienti)
        {
            if (i == null || i.suono != Suono.Nessuno || !suoni.TryGetValue(i.codice, out Suono s)) continue;
            i.suono = s;
            EditorUtility.SetDirty(i);
        }
    }

    private static void PreparaGestore(LibreriaSuoni libreria)
    {
        GestoreSuoni gestore = PreparaScena.Trova<GestoreSuoni>().FirstOrDefault();
        if (gestore == null)
        {
            GameObject go = new GameObject("GestoreSuoni");
            Undo.RegisterCreatedObjectUndo(go, "Crea GestoreSuoni");
            gestore = Undo.AddComponent<GestoreSuoni>(go);
        }
        PreparaCucina.Imposta(gestore, "libreria", libreria);
    }
}
