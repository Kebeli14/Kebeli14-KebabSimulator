using UnityEngine;
using UnityEngine.AI;

/// <summary>Anima il corpo via codice: passi quando cammina, respiro e sguardo quando è fermo.</summary>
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

    private NavMeshAgent agente;
    private float fase;       // Posizione nel ciclo del passo, in radianti
    private float intensita;  // 0 fermo, 1 in cammino
    private float altezzaBacino;
    private int ultimoPasso;
    private float sfasamento; // Così i clienti fermi non si muovono all'unisono

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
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

        // Gambe: angolo negativo = in avanti. Il ginocchio si piega mentre la gamba torna avanti.
        Ruota(ancaSx, -aperturaGambe * passo * intensita);
        Ruota(ancaDx, aperturaGambe * passo * intensita);
        Ruota(ginocchioSx, 42f * Mathf.Max(0f, Mathf.Cos(fase)) * intensita);
        Ruota(ginocchioDx, 42f * Mathf.Max(0f, -Mathf.Cos(fase)) * intensita);

        // Braccia: opposte alle gambe
        Ruota(spallaSx, aperturaBraccia * passo * intensita);
        Ruota(spallaDx, -aperturaBraccia * passo * intensita);
        Ruota(gomitoSx, -10f - 14f * intensita);
        Ruota(gomitoDx, -10f - 14f * intensita);

        // Il corpo si abbassa quando le gambe sono aperte e si alza a metà passo
        float abbassamento = 0.03f * passo * passo * intensita;
        Vector3 p = bacino.localPosition;
        bacino.localPosition = new Vector3(p.x, altezzaBacino - abbassamento, p.z);

        // Da fermo: respiro leggero e sguardo che si sposta lentamente
        float fermo = 1f - intensita;
        busto.localRotation = Quaternion.Euler(3f * intensita + Mathf.Sin(tempo * 1.6f) * fermo, -5f * passo * intensita, 0f);
        testa.localRotation = Quaternion.Euler(0f, (Mathf.PerlinNoise(tempo * 0.25f, 0f) - 0.5f) * 60f * fermo, 0f);
    }

    private static void Ruota(Transform snodo, float gradi) => snodo.localRotation = Quaternion.Euler(gradi, 0f, 0f);
}
