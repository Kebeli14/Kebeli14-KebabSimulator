using UnityEngine;

/// <summary>
/// Va sulla telecamera del giocatore. Con il piatto in mano, davanti allo spiedo compare
/// l'affettatrice: tenendo premuto il click si taglia, e più si muove la lama su e giù
/// lungo la carne, più in fretta si riempie il piatto.
/// </summary>
[RequireComponent(typeof(Interazione))]
public class TaglioCarne : MonoBehaviour
{
    [Tooltip("Porzioni tagliate con una passata su tutta l'altezza della carne.")]
    [SerializeField, Min(0.1f)] private float porzioniPerPassata = 1.1f;

    [Tooltip("Porzioni al secondo tenendo la lama ferma.")]
    [SerializeField, Min(0f)] private float porzioniDaFermo = 0.18f;

    private const float VelocitaMassima = 1.8f; // Passate al secondo: agitare il mouse non serve
    private const float PausaFettine = 0.08f;
    private const float PausaSuono = 0.28f;

    // Dove aspetta l'affettatrice, rispetto agli occhi
    private static readonly Vector3 riposo = new Vector3(0.24f, -0.16f, 0.55f);

    private Interazione interazione;
    private Transform affettatrice;
    private Transform forma; // Modello da cui è stata copiata
    private float avanzamento;
    private float altezzaPrima;
    private bool tagliavaPrima;
    private float prossimaFettina;
    private float prossimoSuono;

    /// <summary>Quanto manca alla prossima porzione, da 0 a 1. Lo legge lo spiedo per scriverlo.</summary>
    public static float Avanzamento { get; private set; }

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => Avanzamento = 0f;

    private void Awake() => interazione = GetComponent<Interazione>();

    private void LateUpdate()
    {
        PiattoCarne piatto = PiattoCarne.InMano;
        Girarrosto spiedo = null;
        RaycastHit colpito = default;
        if (piatto != null && Physics.Raycast(transform.position, transform.forward, out colpito, interazione.distanzaMassima,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            spiedo = colpito.collider.GetComponent<Girarrosto>();
            if (spiedo != null && spiedo.Quantita == 0) spiedo = null;
        }

        MostraAffettatrice(spiedo != null ? piatto : null);
        if (spiedo == null)
        {
            tagliavaPrima = false;
            avanzamento = Avanzamento = 0f;
            return;
        }

        bool taglia = InputGioco.ClickTenuto && !piatto.Pieno && !InputGioco.MenuAperto && Cursor.lockState == CursorLockMode.Locked;
        MuoviAffettatrice(taglia, colpito);
        if (taglia) Taglia(piatto, spiedo, colpito);
        tagliavaPrima = taglia;
        altezzaPrima = colpito.point.y;
        Avanzamento = avanzamento;
    }

    private void Taglia(PiattoCarne piatto, Girarrosto spiedo, RaycastHit colpito)
    {
        // Conta quanto la lama scorre lungo la carne
        float passata = tagliavaPrima ? Mathf.Abs(colpito.point.y - altezzaPrima) / spiedo.AltezzaCarne : 0f;
        avanzamento += Mathf.Min(passata, VelocitaMassima * Time.deltaTime) * porzioniPerPassata + porzioniDaFermo * Time.deltaTime;

        if (Time.time >= prossimaFettina)
        {
            prossimaFettina = Time.time + PausaFettine;
            PezziInVolo.Lancia(piatto.Carne, Cottura.Colore(spiedo.CotturaAttuale), colpito.point, piatto.transform.position, 1, 0.3f, 0.03f);
        }
        if (Time.time >= prossimoSuono)
        {
            prossimoSuono = Time.time + PausaSuono;
            GestoreSuoni.Riproduci(Suono.Strofina, colpito.point, 1.6f, 0.6f);
        }

        if (avanzamento < 1f) return;
        avanzamento = 0f;
        if (!spiedo.TagliaPorzione(out float cottura)) return;
        piatto.Aggiungi(cottura);
        GestoreSuoni.Riproduci(Suono.Carne, colpito.point);
    }

    // ---------- Affettatrice ----------

    private void MostraAffettatrice(PiattoCarne piatto)
    {
        if (piatto != null && affettatrice == null)
        {
            forma = piatto.Affettatrice;
            affettatrice = new AttrezzoInMano(forma, transform, 0f, 0f).Radice;
            affettatrice.localPosition = riposo;
        }
        if (affettatrice != null) affettatrice.gameObject.SetActive(piatto != null);
    }

    private void MuoviAffettatrice(bool taglia, RaycastHit colpito)
    {
        Vector3 meta = riposo;
        if (taglia)
        {
            // La lama è 12 cm davanti all'impugnatura
            meta = transform.InverseTransformPoint(colpito.point - transform.forward * 0.12f);
            meta += Random.insideUnitSphere * 0.003f; // Vibra
        }
        affettatrice.localPosition = Vector3.Lerp(affettatrice.localPosition, meta, 18f * Time.deltaTime);
        affettatrice.localRotation = Quaternion.identity;
    }
}
