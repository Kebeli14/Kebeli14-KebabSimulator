using UnityEngine;

/// <summary>Auto che percorre la strada in linea retta. Frena davanti al giocatore e alle altre auto.</summary>
public class Automobile : MonoBehaviour
{
    [SerializeField] private Renderer[] carrozzeria;

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");
    private static readonly Color[] colori =
    {
        new Color(0.8f, 0.8f, 0.78f), new Color(0.12f, 0.13f, 0.15f), new Color(0.55f, 0.57f, 0.6f),
        new Color(0.7f, 0.13f, 0.1f), new Color(0.16f, 0.3f, 0.55f), new Color(0.2f, 0.4f, 0.28f), new Color(0.85f, 0.68f, 0.2f)
    };

    private const float Accelerazione = 4f;
    private const float Frenata = 13f;
    private const float DistanzaGiocatore = 8f; // Dal centro dell'auto
    private const float DistanzaAuto = 7.5f;
    private const float MezzaCorsia = 1.6f;

    private Traffico traffico; // null = parcheggiata
    private float velocitaCrociera;
    private float velocita;
    private float fine;
    private bool haSuonato;

    private void Awake()
    {
        MaterialPropertyBlock blocco = new MaterialPropertyBlock();
        blocco.SetColor(ProprietaColore, colori[Random.Range(0, colori.Length)]);
        foreach (Renderer r in carrozzeria) r.SetPropertyBlock(blocco);
    }

    /// <summary>lunghezza è la distanza dopo cui l'auto sparisce sotto il portico.</summary>
    public void Parti(Traffico proprietario, float velocitaMedia, float lunghezza)
    {
        traffico = proprietario;
        velocitaCrociera = velocitaMedia;
        velocita = velocitaMedia;
        fine = lunghezza;
        AudioSource motore = GestoreSuoni.CreaCiclo(Suono.Motore, transform);
        if (motore != null) motore.pitch = Random.Range(0.85f, 1.2f);
    }

    private void Update()
    {
        if (traffico == null) return;

        bool persona = Davanti(traffico.Giocatore.position, DistanzaGiocatore);
        bool libera = !persona && !traffico.AutoDavanti(this, DistanzaAuto);

        velocita = Mathf.MoveTowards(velocita, libera ? velocitaCrociera : 0f, (libera ? Accelerazione : Frenata) * Time.deltaTime);
        float passo = velocita * Time.deltaTime;
        transform.position += transform.forward * passo;
        fine -= passo;

        // Un colpo di clacson a chi sta in mezzo alla strada
        if (persona && velocita <= 0.1f && !haSuonato)
        {
            haSuonato = true;
            GestoreSuoni.Riproduci(Suono.Consegna, transform.position, 1.15f);
        }

        if (fine <= 0f) traffico.Togli(this);
    }

    public bool Davanti(Vector3 punto, float distanza)
    {
        Vector3 d = punto - transform.position;
        float avanti = Vector3.Dot(d, transform.forward);
        return avanti > 0f && avanti < distanza && Mathf.Abs(Vector3.Dot(d, transform.right)) < MezzaCorsia;
    }
}
