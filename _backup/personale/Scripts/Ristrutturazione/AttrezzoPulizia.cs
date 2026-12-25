using UnityEngine;

public enum TipoAttrezzo { Mocio, Spugna }

/// <summary>
/// Mocio (pavimento) o spugna (muri). Con l'attrezzo in mano si guarda una macchia
/// e si tiene premuto il click.
/// </summary>
[RequireComponent(typeof(OggettoRaccoglibile))]
public class AttrezzoPulizia : MonoBehaviour
{
    [SerializeField] private TipoAttrezzo tipo;

    [Tooltip("Secondi per togliere una macchia.")]
    [SerializeField, Min(0.1f)] private float secondiPerMacchia = 1.6f;

    private const float DistanzaMassima = 3f;
    private const float PausaSuono = 0.3f;
    private const float Oscillazione = 0.09f;

    /// <summary>Attrezzo che il giocatore ha in mano adesso, oppure null.</summary>
    public static AttrezzoPulizia InMano { get; private set; }

    public TipoAttrezzo Tipo => tipo;

    private OggettoRaccoglibile oggetto;
    private float prossimoSuono;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => InMano = null;

    private void Awake() => oggetto = GetComponent<OggettoRaccoglibile>();

    private void OnDisable()
    {
        if (InMano == this) InMano = null;
    }

    private void Update()
    {
        if (!oggetto.InMano)
        {
            if (InMano == this) InMano = null;
            return;
        }
        InMano = this;

        Macchia macchia = MacchiaMirata();
        bool pulisce = macchia != null && macchia.Attrezzo == tipo && InputGioco.ClickTenuto
                       && !InputGioco.MenuAperto && Cursor.lockState == CursorLockMode.Locked;

        // Avanti e indietro mentre strofina, poi torna al suo posto
        Vector3 meta = pulisce ? new Vector3(Mathf.Sin(Time.time * 14f) * Oscillazione, 0f, Mathf.Cos(Time.time * 7f) * Oscillazione + 0.15f) : Vector3.zero;
        transform.localPosition = Vector3.Lerp(transform.localPosition, meta, 14f * Time.deltaTime);

        if (!pulisce) return;
        macchia.Pulisci(Time.deltaTime / secondiPerMacchia);
        if (Time.time < prossimoSuono) return;
        prossimoSuono = Time.time + PausaSuono;
        GestoreSuoni.Riproduci(Suono.Strofina, macchia.transform.position);
    }

    private static Macchia MacchiaMirata()
    {
        Camera occhi = Camera.main;
        if (occhi == null) return null;
        Transform t = occhi.transform;
        return Physics.Raycast(t.position, t.forward, out RaycastHit h, DistanzaMassima, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? h.collider.GetComponent<Macchia>()
            : null;
    }
}
