using UnityEngine;

/// <summary>Macchia su un muro o sul pavimento. La crea GestoreSporco e sbiadisce mentre viene pulita.</summary>
public class Macchia : MonoBehaviour, IInformazione
{
    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private MeshRenderer disegno;
    private MaterialPropertyBlock blocco;
    private GestoreSporco gestore;

    public bool SulMuro { get; private set; }
    public int Variante { get; private set; }

    /// <summary>1 = intatta, 0 = pulita.</summary>
    public float Quantita { get; private set; } = 1f;

    public TipoAttrezzo Attrezzo => SulMuro ? TipoAttrezzo.Spugna : TipoAttrezzo.Mocio;

    public string Informazione
    {
        get
        {
            AttrezzoPulizia inMano = AttrezzoPulizia.InMano;
            if (inMano == null || inMano.Tipo != Attrezzo) return SulMuro ? "Macchia: serve la spugna" : "Macchia: serve il mocio";
            return "[Click] Tieni premuto per pulire";
        }
    }

    public void Prepara(GestoreSporco proprietario, bool sulMuro, int variante, float quantita)
    {
        gestore = proprietario;
        SulMuro = sulMuro;
        Variante = variante;
        Quantita = quantita;
        disegno = GetComponent<MeshRenderer>();
        blocco = new MaterialPropertyBlock();
        AggiornaTrasparenza();
    }

    public void Pulisci(float quanto)
    {
        Quantita -= quanto;
        if (Quantita > 0f)
        {
            AggiornaTrasparenza();
            return;
        }

        GestoreSuoni.Riproduci(Suono.Pulito, transform.position);
        gestore.Togli(this);
    }

    private void AggiornaTrasparenza()
    {
        blocco.SetColor(ProprietaColore, new Color(1f, 1f, 1f, Mathf.Clamp01(Quantita)));
        disegno.SetPropertyBlock(blocco);
    }
}
