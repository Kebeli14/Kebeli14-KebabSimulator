using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Salva (F5) e carica (F9) la partita in un file JSON.</summary>
public class GestoreSalvataggio : MonoBehaviour
{
    private const string NomeFile = "salvataggio.json";

    [SerializeField] private Catalogo catalogo;

    // Scritta da "Prepara scena": serve a capire se la scena è rimasta indietro rispetto agli script
    [SerializeField, HideInInspector] private int versioneScena;

    public int VersioneScena => versioneScena;

    private static readonly List<ISalvabile> salvabili = new List<ISalvabile>();
    private static readonly HashSet<string> idEliminati = new HashSet<string>();

    /// <summary>Catalogo usato per ricreare oggetti e ingredienti.</summary>
    public static Catalogo Catalogo { get; private set; }

    /// <summary>Scattano prima e dopo ogni caricamento riuscito.</summary>
    public static event Action InizioCaricamento;
    public static event Action FineCaricamento;

    /// <summary>Se non è null, salvare è vietato e questo testo spiega perché.</summary>
    public static string MotivoBlocco { get; set; }

    private static string Percorso => Path.Combine(Application.persistentDataPath, NomeFile);

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera()
    {
        salvabili.Clear();
        idEliminati.Clear();
        Catalogo = null;
        MotivoBlocco = null;
        InizioCaricamento = null;
        FineCaricamento = null;
    }

    private void Awake() => Catalogo = catalogo;

    public static void Registra(ISalvabile s)
    {
        if (!salvabili.Contains(s)) salvabili.Add(s);
    }

    public static void Rimuovi(ISalvabile s) => salvabili.Remove(s);

    /// <summary>Ricorda che un oggetto della scena di partenza non esiste più.</summary>
    public static void SegnaEliminato(string id) => idEliminati.Add(id);

    private void Update()
    {
        if (InputGioco.SalvaPremuto) Salva();
        else if (InputGioco.CaricaPremuto) Carica();
    }

    public void Salva()
    {
        if (MotivoBlocco != null)
        {
            Notifiche.MostraErrore(MotivoBlocco);
            return;
        }

        DatiSalvataggio dati = new DatiSalvataggio { versione = DatiSalvataggio.VersioneCorrente };
        foreach (ISalvabile s in salvabili) s.Salva(dati);
        dati.idEliminati.AddRange(idEliminati);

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
            Notifiche.MostraErrore("Salvataggio non riuscito");
        }
    }

    public void Carica()
    {
        if (!File.Exists(Percorso))
        {
            Notifiche.MostraErrore("Nessuna partita salvata");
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
            Notifiche.MostraErrore("Salvataggio illeggibile");
            return;
        }

        if (dati == null || dati.versione != DatiSalvataggio.VersioneCorrente)
        {
            Notifiche.MostraErrore("Salvataggio non compatibile");
            return;
        }

        InizioCaricamento?.Invoke();

        // Prima gli spazi: muri e mobili delle espansioni devono esistere quando tocca a loro
        foreach (ISalvabile s in salvabili.ToArray()) if (s is ICaricaPerPrimo) s.Carica(dati);
        RicostruisciOggetti(dati);
        RicostruisciArredi(dati);

        // Copia della lista: un Carica potrebbe creare o distruggere oggetti
        foreach (ISalvabile s in salvabili.ToArray()) if (!(s is ICaricaPerPrimo)) s.Carica(dati);
        FineCaricamento?.Invoke();
        Notifiche.Mostra("Partita caricata");
    }

    /// <summary>Come RicostruisciOggetti, ma per i mobili.</summary>
    private static void RicostruisciArredi(DatiSalvataggio dati)
    {
        HashSet<string> salvati = new HashSet<string>();
        foreach (DatiArredo d in dati.arredi) salvati.Add(d.id);

        HashSet<string> presenti = new HashSet<string>();
        foreach (ISalvabile s in salvabili.ToArray())
        {
            if (!(s is OggettoPiazzabile mobile)) continue;

            bool daTogliere = idEliminati.Contains(mobile.Id) || (mobile.CreatoInGioco && !salvati.Contains(mobile.Id));
            if (daTogliere) mobile.Rimuovi(false);
            else presenti.Add(mobile.Id);
        }

        foreach (DatiArredo d in dati.arredi)
        {
            if (presenti.Contains(d.id)) continue;

            if (string.IsNullOrEmpty(d.codice)) continue; // Pezzo del locale che non esiste più

            Arredo arredo = Catalogo != null ? Catalogo.TrovaArredo(d.codice) : null;
            if (arredo == null || arredo.prefab == null)
            {
                Debug.LogWarning($"Impossibile ricreare l'arredo '{d.codice}': manca nel Catalogo.");
                continue;
            }

            OggettoPiazzabile nuovo = Instantiate(arredo.prefab, d.posizione, d.rotazione);
            nuovo.name = arredo.nome;
            nuovo.ImpostaIdentita(d.id, d.creatoInGioco);
        }
    }

    /// <summary>Fa combaciare gli oggetti in scena con quelli del salvataggio.</summary>
    private static void RicostruisciOggetti(DatiSalvataggio dati)
    {
        idEliminati.Clear();
        idEliminati.UnionWith(dati.idEliminati);

        HashSet<string> salvati = new HashSet<string>();
        foreach (DatiOggetto d in dati.oggetti) salvati.Add(d.id);

        // 1. Toglie ciò che al momento del salvataggio non c'era
        HashSet<string> presenti = new HashSet<string>();
        foreach (ISalvabile s in salvabili.ToArray())
        {
            if (!(s is OggettoRaccoglibile oggetto)) continue;

            bool daTogliere = idEliminati.Contains(oggetto.Id)
                              || (oggetto.CreatoInGioco && !salvati.Contains(oggetto.Id));
            if (daTogliere) oggetto.Distruggi();
            else presenti.Add(oggetto.Id);
        }

        // 2. Ricrea ciò che manca: posizione e contenuto li imposta poi Carica
        foreach (DatiOggetto d in dati.oggetti)
        {
            if (presenti.Contains(d.id)) continue;

            OggettoRaccoglibile prefab = Catalogo != null ? Catalogo.TrovaOggetto(d.tipo) : null;
            if (prefab == null)
            {
                Debug.LogWarning($"Impossibile ricreare un oggetto di tipo '{d.tipo}': manca nel Catalogo.");
                continue;
            }

            OggettoRaccoglibile nuovo = Instantiate(prefab, d.posizione, d.rotazione);
            nuovo.name = prefab.name;
            nuovo.ImpostaIdentita(d.id, d.creatoInGioco);
        }
    }
}
