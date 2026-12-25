using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Anima il corpo via codice: passi quando cammina, respiro e sguardo quando è fermo,
/// posa da seduto e morsi al kebab.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class AnimazioneCliente : MonoBehaviour
{
    [Header("Snodi")]
    [SerializeField] private Transform bacino;
    [SerializeField] private Transform busto;
    [SerializeField] private Transform testa;
    [SerializeField] private Transform spallaSx;
    [SerializeField] private Transform spallaDx;
    [SerializeField] private Transform gomitoSx;
    [SerializeField] private Transform gomitoDx;
    [SerializeField] private Transform ancaSx;
    [SerializeField] private Transform ancaDx;
    [SerializeField] private Transform ginocchioSx;
    [SerializeField] private Transform ginocchioDx;

    [Header("Camminata")]
    [Tooltip("Metri percorsi con due passi. Se i piedi scivolano, cambia questo valore.")]
    [SerializeField, Min(0.1f)] private float lunghezzaFalcata = 1.35f;
    [SerializeField] private float aperturaGambe = 24f;
    [SerializeField] private float aperturaBraccia = 20f;

    [Header("A tavola")]
    [SerializeField, Min(1f)] private float secondiTraMorsi = 4f;

    // Misure del modello: servono a far combaciare il bacino con il sedile
    private const float AltezzaAnche = 0.88f;
    private const float SpessoreCoscia = 0.085f;
    // Quando il giocatore passa vicino il corpo si scansa, per lasciargli spazio
    private const float SpazioGiocatore = 0.62f;
    private const float ScansoMassimo = 0.42f;
    private const float VelocitaScanso = 1.8f;

    private const float LungoBraccio = 0.28f;
    private const float LungoAvambraccio = 0.33f; // Fino al palmo

    private NavMeshAgent agente;
    private Collider corpo;
    private Vector3 scanso; // In metri, in orizzontale
    private float seduto;   // 0 in piedi, 1 seduto
    private float trasporto; // 1 quando ha il kebab in mano
    private float morso;    // 1 quando il kebab è alla bocca
    private float tempoMorso;
    private float fase;       // Posizione nel ciclo del passo, in radianti
    private float intensita;  // 0 fermo, 1 in cammino
    private float altezzaBacino;
    private int ultimoPasso;
    private float sfasamento; // Così i clienti fermi non si muovono all'unisono

    public bool Seduto { get; set; }
    public bool ConKebab { get; set; }
    public bool Mangia { get; set; }

    /// <summary>Punti a cui portare le mani, per esempio sul manico del mocio. Null = braccio libero.</summary>
    public Transform PresaDestra { get; set; }
    public Transform PresaSinistra { get; set; }

    /// <summary>Punto dell'avambraccio a cui attaccare ciò che tiene in mano.</summary>
    public Transform Mano => gomitoDx;
    public Transform ManoSinistra => gomitoSx;

    /// <summary>Quanto deve stare in alto l'origine del cliente perché poggi sul sedile.</summary>
    public float AltezzaDaSeduto(float altezzaSedile) => altezzaSedile - (AltezzaAnche - SpessoreCoscia) * transform.localScale.y;

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        corpo = GetComponent<Collider>();
        altezzaBacino = bacino.localPosition.y;
        sfasamento = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float velocita = agente.velocity.magnitude;
        fase = Mathf.Repeat(fase + velocita / lunghezzaFalcata * Mathf.PI * 2f * Time.deltaTime, Mathf.PI * 2f);
        intensita = Mathf.MoveTowards(intensita, Mathf.Clamp01(velocita / 1.2f), 4f * Time.deltaTime);

        // Un piede tocca terra quando le gambe sono più aperte, cioè due volte per ciclo
        int passoAttuale = Mathf.FloorToInt(fase / Mathf.PI + 0.5f) % 2;
        if (passoAttuale != ultimoPasso && intensita > 0.3f) GestoreSuoni.Riproduci(Suono.PassoCliente, transform.position);
        ultimoPasso = passoAttuale;

        float passo = Mathf.Sin(fase);
        float tempo = Time.time + sfasamento;

        seduto = Mathf.MoveTowards(seduto, Seduto ? 1f : 0f, 1.6f * Time.deltaTime);
        trasporto = Mathf.MoveTowards(trasporto, ConKebab ? 1f : 0f, 3f * Time.deltaTime);
        AggiornaMorso();
        float s = Mathf.SmoothStep(0f, 1f, seduto);
        float m = Mathf.SmoothStep(0f, 1f, morso);

        // Gambe: angolo negativo = in avanti. Il ginocchio si piega mentre la gamba torna avanti.
        Ruota(ancaSx, Mathf.Lerp(-aperturaGambe * passo * intensita, -86f, s));
        Ruota(ancaDx, Mathf.Lerp(aperturaGambe * passo * intensita, -84f, s));
        Ruota(ginocchioSx, Mathf.Lerp(42f * Mathf.Max(0f, Mathf.Cos(fase)) * intensita, 84f, s));
        Ruota(ginocchioDx, Mathf.Lerp(42f * Mathf.Max(0f, -Mathf.Cos(fase)) * intensita, 80f, s));

        // Braccio sinistro: opposto alle gambe, oppure appoggiato al tavolo
        Ruota(spallaSx, Mathf.Lerp(aperturaBraccia * passo * intensita, -42f, s));
        Ruota(gomitoSx, Mathf.Lerp(-10f - 14f * intensita, -53f, s));

        // Braccio destro: libero, con il kebab davanti al petto, oppure alla bocca
        float spalla = Mathf.Lerp(-aperturaBraccia * passo * intensita, -12f, trasporto);
        float gomito = Mathf.Lerp(-10f - 14f * intensita, -80f, trasporto);
        spalla = Mathf.Lerp(Mathf.Lerp(spalla, -32f, s), -49f, m);
        gomito = Mathf.Lerp(Mathf.Lerp(gomito, -78f, s), -97f, m);
        spallaDx.localRotation = Quaternion.Euler(spalla, Mathf.Lerp(-12f * s, -57f, m), 0f);
        Ruota(gomitoDx, gomito);

        // Il corpo si abbassa quando le gambe sono aperte e si alza a metà passo
        float abbassamento = 0.03f * passo * passo * intensita;
        AggiornaScanso();
        Vector3 lato = transform.InverseTransformVector(scanso);
        bacino.localPosition = new Vector3(lato.x, altezzaBacino - abbassamento, lato.z);

        // Da fermo: respiro leggero e sguardo che si sposta lentamente
        float fermo = 1f - intensita;
        busto.localRotation = Quaternion.Euler(3f * intensita + 5f * s + 3f * m + Mathf.Sin(tempo * 1.6f) * fermo, -5f * passo * intensita, 0f);
        testa.localRotation = Quaternion.Euler(10f * m, (Mathf.PerlinNoise(tempo * 0.25f, 0f) - 0.5f) * 60f * fermo * (1f - m), 0f);
    }

    /// <summary>
    /// Il giocatore può attraversare la gente: intanto il corpo si sposta di lato, così
    /// nella fila e dietro al bancone si passa sempre.
    /// </summary>
    private void AggiornaScanso()
    {
        Vector3 meta = Vector3.zero;
        PlayerMovement giocatore = PlayerMovement.Attuale;
        if (giocatore != null && giocatore.Controller.enabled)
        {
            // Va ripetuto: Unity lo dimentica quando il CharacterController viene spento (caricamento)
            if (corpo != null) Physics.IgnoreCollision(corpo, giocatore.Controller);

            Vector3 via = transform.position - giocatore.transform.position;
            bool stessoPiano = Mathf.Abs(via.y) < 1.5f;
            via.y = 0f;
            float distanza = via.magnitude;
            if (!Seduto && stessoPiano && distanza < SpazioGiocatore)
            {
                Vector3 verso = distanza > 0.05f ? via / distanza : giocatore.transform.right;
                meta = verso * Mathf.Min(SpazioGiocatore - distanza, ScansoMassimo);
            }
        }
        scanso = Vector3.MoveTowards(scanso, meta, VelocitaScanso * Time.deltaTime);
    }

    // Dopo Update, quando busto e attrezzo sono già al loro posto
    private void LateUpdate()
    {
        if (PresaDestra != null) Afferra(spallaDx, gomitoDx, PresaDestra.position, 35f);
        if (PresaSinistra != null) Afferra(spallaSx, gomitoSx, PresaSinistra.position, -55f);
    }

    /// <summary>
    /// Piega spalla e gomito in modo che la mano arrivi nel punto indicato.
    /// apertura porta il gomito in fuori, così non entra nel busto.
    /// </summary>
    private static void Afferra(Transform spalla, Transform gomito, Vector3 punto, float apertura)
    {
        Vector3 meta = spalla.parent.InverseTransformPoint(punto) - spalla.localPosition;
        float distanza = Mathf.Clamp(meta.magnitude, 0.12f, LungoBraccio + LungoAvambraccio - 0.005f);

        // Teorema del coseno: quanto si piega il gomito perché la mano stia a quella distanza
        float coseno = (distanza * distanza - LungoBraccio * LungoBraccio - LungoAvambraccio * LungoAvambraccio) / (2f * LungoBraccio * LungoAvambraccio);
        float piega = Mathf.Acos(Mathf.Clamp(coseno, -1f, 1f));
        gomito.localRotation = Quaternion.Euler(-piega * Mathf.Rad2Deg, 0f, 0f);

        Vector3 mano = new Vector3(0f, -LungoBraccio - LungoAvambraccio * Mathf.Cos(piega), LungoAvambraccio * Mathf.Sin(piega));
        spalla.localRotation = Quaternion.AngleAxis(apertura, meta) * Quaternion.FromToRotation(mano, meta);
    }

    /// <summary>Porta il kebab alla bocca, lo tiene un attimo e lo riabbassa.</summary>
    private void AggiornaMorso()
    {
        if (!Mangia)
        {
            tempoMorso = 0f;
            morso = Mathf.MoveTowards(morso, 0f, 2f * Time.deltaTime);
            return;
        }

        tempoMorso += Time.deltaTime;
        bool allaBocca = tempoMorso > secondiTraMorsi - 1.3f;
        float prima = morso;
        morso = Mathf.MoveTowards(morso, allaBocca ? 1f : 0f, 2f * Time.deltaTime);
        if (prima < 1f && morso >= 1f) GestoreSuoni.Riproduci(Suono.Insalata, testa.position, 0.8f, 0.4f); // Croc

        if (tempoMorso >= secondiTraMorsi) tempoMorso = Random.Range(-1f, 0f); // Ritmo un po' irregolare
    }

    private static void Ruota(Transform snodo, float gradi) => snodo.localRotation = Quaternion.Euler(gradi, 0f, 0f);
}
