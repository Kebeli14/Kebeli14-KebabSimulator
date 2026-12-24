using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Salva (F5) e carica (F9) la partita in un file JSON.</summary>
public class GestoreSalvataggio : MonoBehaviour
{
    private const string NomeFile = "salvataggio.json";

    private static readonly List<ISalvabile> salvabili = new List<ISalvabile>();

    private static string Percorso => Path.Combine(Application.persistentDataPath, NomeFile);

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => salvabili.Clear();

    public static void Registra(ISalvabile s)
    {
        if (!salvabili.Contains(s)) salvabili.Add(s);
    }

    public static void Rimuovi(ISalvabile s) => salvabili.Remove(s);

    private void Update()
    {
        if (InputGioco.SalvaPremuto) Salva();
        else if (InputGioco.CaricaPremuto) Carica();
    }

    public void Salva()
    {
        DatiSalvataggio dati = new DatiSalvataggio { versione = DatiSalvataggio.VersioneCorrente };
        foreach (ISalvabile s in salvabili) s.Salva(dati);

        try
        {
            // Scrive prima un file temporaneo: se il gioco si chiude a metà,
            // il salvataggio precedente resta intatto
            string temporaneo = Percorso + ".tmp";
            File.WriteAllText(temporaneo, JsonUtility.ToJson(dati, true));

            if (File.Exists(Percorso)) File.Replace(temporaneo, Percorso, Percorso + ".bak");
            else File.Move(temporaneo, Percorso);

            Notifiche.Mostra("Partita salvata");
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogException(e);
            Notifiche.Mostra("Salvataggio non riuscito");
        }
    }

    public void Carica()
    {
        if (!File.Exists(Percorso))
        {
            Notifiche.Mostra("Nessuna partita salvata");
            return;
        }

        DatiSalvataggio dati;
        try
        {
            dati = JsonUtility.FromJson<DatiSalvataggio>(File.ReadAllText(Percorso));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        {
            Debug.LogException(e);
            Notifiche.Mostra("Salvataggio illeggibile");
            return;
        }

        if (dati == null || dati.versione != DatiSalvataggio.VersioneCorrente)
        {
            Notifiche.Mostra("Salvataggio non compatibile");
            return;
        }

        // Copia della lista: un Carica potrebbe creare o distruggere oggetti
        foreach (ISalvabile s in salvabili.ToArray()) s.Carica(dati);
        Notifiche.Mostra("Partita caricata");
    }
}
