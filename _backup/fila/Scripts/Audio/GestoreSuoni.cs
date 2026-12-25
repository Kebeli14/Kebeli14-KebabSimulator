using UnityEngine;

/// <summary>
/// Riproduce i suoni del gioco. Da qualunque script basta:
/// GestoreSuoni.Riproduci(Suono.Cassa) oppure, per un suono che arriva da un punto,
/// GestoreSuoni.Riproduci(Suono.Carne, transform.position).
/// </summary>
[DefaultExecutionOrder(-100)] // Pronto prima di tutti gli altri
public class GestoreSuoni : MonoBehaviour
{
    [SerializeField] private LibreriaSuoni libreria;
    [SerializeField, Range(0f, 1f)] private float volumeGenerale = 1f;

    [Tooltip("Oltre questa distanza, in metri, un suono non si sente più.")]
    [SerializeField, Min(1f)] private float distanzaMassima = 14f;

    // Suoni contemporanei al massimo: superato il limite si riusa il più vecchio
    private const int Canali = 20;

    private static GestoreSuoni istanza;

    private AudioSource[] canali;
    private int prossimo;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => istanza = null;

    private void Awake()
    {
        istanza = this;
        canali = new AudioSource[Canali];
        for (int i = 0; i < Canali; i++) canali[i] = CreaCanale("Canale " + i, transform);
    }

    private void Start()
    {
        AudioSource citta = CreaCiclo(Suono.Citta, transform);
        if (citta != null) citta.spatialBlend = 0f; // Sottofondo, uguale ovunque
    }

    private AudioSource CreaCanale(string nome, Transform padre)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(padre, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 1.5f;
        s.maxDistance = distanzaMassima;
        s.dopplerLevel = 0f;
        return s;
    }

    /// <summary>Suono senza posizione: interfaccia, avvisi, soldi.</summary>
    public static void Riproduci(Suono suono)
    {
        if (istanza != null) istanza.Suona(suono, null, 1f, 1f);
    }

    /// <summary>Suono che arriva da un punto. altezza sopra 1 è più acuto, sotto 1 più grave.</summary>
    public static void Riproduci(Suono suono, Vector3 punto, float altezza = 1f, float volume = 1f)
    {
        if (istanza != null) istanza.Suona(suono, punto, altezza, volume);
    }

    private void Suona(Suono suono, Vector3? punto, float altezza, float volume)
    {
        LibreriaSuoni.Voce voce = VoceValida(suono);
        if (voce == null) return;

        AudioSource s = canali[prossimo];
        prossimo = (prossimo + 1) % Canali;

        s.Stop();
        s.clip = voce.clip[Random.Range(0, voce.clip.Length)];
        s.volume = voce.volume * volume * volumeGenerale;
        s.pitch = altezza * Random.Range(1f - voce.variazione, 1f + voce.variazione);
        s.spatialBlend = punto.HasValue ? 1f : 0f;
        s.ignoreListenerPause = !punto.HasValue; // In pausa si sentono solo i suoni dei menu
        if (punto.HasValue) s.transform.position = punto.Value;
        s.Play();
    }

    /// <summary>
    /// Suono continuo attaccato a un oggetto, per esempio lo sfrigolio della carne.
    /// Restituisce null se manca il file. Il volume di base è in VolumeDi.
    /// </summary>
    public static AudioSource CreaCiclo(Suono suono, Transform padre)
    {
        LibreriaSuoni.Voce voce = istanza != null ? istanza.VoceValida(suono) : null;
        if (voce == null) return null;

        AudioSource s = istanza.CreaCanale("Suono " + suono, padre);
        s.clip = voce.clip[0];
        s.loop = true;
        s.spatialBlend = 1f;
        s.volume = VolumeDi(suono);
        s.time = Random.Range(0f, s.clip.length * 0.9f); // Due girarrosti non suonano all'unisono
        s.Play();
        return s;
    }

    public static float VolumeDi(Suono suono)
    {
        LibreriaSuoni.Voce voce = istanza != null ? istanza.VoceValida(suono) : null;
        return voce != null ? voce.volume * istanza.volumeGenerale : 0f;
    }

    private LibreriaSuoni.Voce VoceValida(Suono suono)
    {
        if (suono == Suono.Nessuno || libreria == null) return null;
        LibreriaSuoni.Voce voce = libreria.Trova(suono);
        return voce != null && voce.clip != null && voce.clip.Length > 0 && voce.clip[0] != null ? voce : null;
    }
}
