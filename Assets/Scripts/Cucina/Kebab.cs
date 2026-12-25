using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Va sulla piadina. Tiene l'elenco degli ingredienti aggiunti, li disegna
/// e alla fine si incarta diventando un kebab pronto da consegnare.
/// </summary>
[RequireComponent(typeof(OggettoRaccoglibile))]
public class Kebab : MonoBehaviour, IStatoOggetto
{
    [SerializeField] private Material materialeCarta;

    [Tooltip("Quante volte si può aggiungere lo stesso ingrediente.")]
    [SerializeField, Min(1)] private int porzioniMassime = 2;

    [Tooltip("Dimensione dell'oggetto una volta incartato.")]
    [SerializeField] private Vector3 scalaIncartato = new Vector3(0.11f, 0.14f, 0.11f);

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private const float DistanzaPreparazione = 1.7f; // Quanto può essere lontana la vaschetta dalla piadina

    private static readonly List<Kebab> tutti = new List<Kebab>();

    private readonly List<Ingrediente> ingredienti = new List<Ingrediente>();
    private OggettoRaccoglibile oggetto;
    private Renderer disegno;
    private Transform contenitore; // Contiene i pezzetti di cibo visibili
    private Vector3 scalaAperta;
    private Material materialeAperto;
    private float sommaCotture;
    private int porzioniCarne;

    public IReadOnlyList<Ingrediente> Ingredienti => ingredienti;
    public bool Incartato { get; private set; }
    public bool Vuoto => ingredienti.Count == 0;

    /// <summary>Cottura media della carne (0 se non ce n'è).</summary>
    public float CotturaCarne => porzioniCarne > 0 ? sommaCotture / porzioniCarne : 0f;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutti.Clear();

    private void OnEnable() => tutti.Add(this);
    private void OnDisable() => tutti.Remove(this);

    /// <summary>La piadina ancora aperta, appoggiata vicino a quel punto, oppure null.</summary>
    public static Kebab Appoggiato(Vector3 vicinoA)
    {
        Kebab scelto = null;
        float migliore = DistanzaPreparazione;
        foreach (Kebab k in tutti)
        {
            // Quelle in mano a cuoco e clienti hanno OggettoRaccoglibile spento
            if (k.Incartato || !k.oggetto.enabled || k.oggetto.InMano) continue;
            float d = Vector3.Distance(k.transform.position, vicinoA);
            if (d >= migliore) continue;
            migliore = d;
            scelto = k;
        }
        return scelto;
    }

    private void Awake()
    {
        oggetto = GetComponent<OggettoRaccoglibile>();
        disegno = GetComponent<Renderer>();
        scalaAperta = transform.localScale;
        materialeAperto = disegno.sharedMaterial;
    }

    public int Conta(Ingrediente ingrediente)
    {
        int quanti = 0;
        foreach (Ingrediente i in ingredienti)
        {
            if (i == ingrediente) quanti++;
        }
        return quanti;
    }

    public bool PuoAggiungere(Ingrediente ingrediente)
    {
        return ingrediente != null && !Incartato && Conta(ingrediente) < porzioniMassime;
    }

    /// <summary>Aggiunge una porzione. La cottura conta solo per la carne.</summary>
    public void Aggiungi(Ingrediente ingrediente, float cottura = Cottura.Ideale)
    {
        if (!PuoAggiungere(ingrediente)) return;

        ingredienti.Add(ingrediente);
        if (ingrediente.usaCottura)
        {
            sommaCotture += cottura;
            porzioniCarne++;
        }

        GestoreSuoni.Riproduci(ingrediente.suono, transform.position);
        Aggiorna();
    }

    public void Incarta()
    {
        if (Incartato || Vuoto) return;
        Incartato = true;
        GestoreSuoni.Riproduci(Suono.Carta, transform.position);
        float sotto = transform.position.y - scalaAperta.y;
        Aggiorna();

        // Incartato sul piano: si arrotola lì dov'è, già sdraiato
        if (!oggetto.enabled || oggetto.InMano) return;
        Vector3 posto = new Vector3(transform.position.x, sotto + oggetto.MezzaMisuraDaPosato.y + 0.002f, transform.position.z);
        oggetto.TornaLibero(posto, oggetto.RotazioneDaPosato(Quaternion.Euler(0f, transform.eulerAngles.y, 0f)));
    }

    // ---------- Aspetto ----------

    private void Aggiorna()
    {
        transform.localScale = Incartato ? scalaIncartato : scalaAperta;
        disegno.sharedMaterial = Incartato && materialeCarta != null ? materialeCarta : materialeAperto;
        oggetto.Descrivi(Incartato ? "Kebab" : null, ElencoIngredienti());
        DisegnaPezzi();
    }

    private string ElencoIngredienti()
    {
        StringBuilder testo = new StringBuilder();
        for (int i = 0; i < ingredienti.Count; i++)
        {
            Ingrediente ingrediente = ingredienti[i];
            if (ingredienti.IndexOf(ingrediente) != i) continue; // Già scritto

            if (testo.Length > 0) testo.Append(", ");
            testo.Append(ingrediente.nome);
            if (ingrediente.usaCottura) testo.Append(' ').Append(Cottura.Descrivi(CotturaCarne));
            if (Conta(ingrediente) > 1) testo.Append(" x").Append(Conta(ingrediente));
        }
        return testo.ToString();
    }

    private void DisegnaPezzi()
    {
        if (contenitore != null)
        {
            // Destroy agisce a fine frame: va staccato subito per non contarlo nell'ingombro
            contenitore.gameObject.SetActive(false);
            contenitore.SetParent(null);
            Destroy(contenitore.gameObject);
        }

        contenitore = new GameObject("Ingredienti").transform;
        contenitore.SetParent(transform, false);

        // Annulla la scala schiacciata della piadina, così i pezzetti non si deformano
        Vector3 s = transform.localScale;
        contenitore.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        for (int strato = 0; strato < ingredienti.Count; strato++) DisegnaStrato(ingredienti[strato], strato);
    }

    private void DisegnaStrato(Ingrediente ingrediente, int strato)
    {
        if (ingrediente.mesh == null) return;

        bool formaUnica = ingrediente.pezzi == 1;
        if (formaUnica && Incartato) return; // Sotto la carta non si vede

        // Il cilindro di Unity è alto 2 unità: la faccia superiore è a 1 * scala
        float cima = transform.localScale.y;

        // Aperto: pezzetti sparsi sulla piadina. Incartato: spuntano solo dalla cima.
        Vector2 area = Incartato ? new Vector2(0.03f, 0.03f) : new Vector2(0.17f, 0.11f);
        int quanti = Incartato ? 2 : ingrediente.pezzi;
        float altezza = Incartato ? cima : cima + 0.006f + strato * 0.008f;

        // Numeri casuali fissi: ricaricando la partita il kebab resta identico
        System.Random casuale = new System.Random(strato * 97 + 13);

        for (int i = 0; i < quanti; i++)
        {
            double angolo = casuale.NextDouble() * System.Math.PI * 2.0;
            double raggio = formaUnica ? 0.0 : System.Math.Sqrt(casuale.NextDouble());

            GameObject pezzo = new GameObject(ingrediente.nome);
            pezzo.transform.SetParent(contenitore, false);
            pezzo.transform.localPosition = new Vector3(
                (float)(System.Math.Cos(angolo) * raggio) * area.x,
                altezza,
                (float)(System.Math.Sin(angolo) * raggio) * area.y);
            pezzo.transform.localRotation = formaUnica
                ? Quaternion.Euler(0f, casuale.Next(2) * 180f, 0f)
                : Quaternion.Euler(casuale.Next(-12, 13), (float)casuale.NextDouble() * 360f, casuale.Next(-12, 13));
            pezzo.transform.localScale = ingrediente.dimensionePezzo;

            pezzo.AddComponent<MeshFilter>().sharedMesh = ingrediente.mesh;
            MeshRenderer r = pezzo.AddComponent<MeshRenderer>();
            if (ingrediente.materiali != null && ingrediente.materiali.Length > 0) r.sharedMaterials = ingrediente.materiali;
            else r.sharedMaterial = ingrediente.materiale;

            if (ingrediente.usaCottura)
            {
                MaterialPropertyBlock blocco = new MaterialPropertyBlock();
                blocco.SetColor(ProprietaColore, Cottura.Colore(CotturaCarne));
                r.SetPropertyBlock(blocco);
            }
        }
    }

    // ---------- Salvataggio ----------

    public void Scrivi(DatiOggetto dati)
    {
        foreach (Ingrediente i in ingredienti) dati.ingredienti.Add(i.codice);
        dati.cotturaCarne = CotturaCarne;
        dati.incartato = Incartato;
    }

    public void Leggi(DatiOggetto dati)
    {
        ingredienti.Clear();
        porzioniCarne = 0;

        foreach (string codice in dati.ingredienti)
        {
            Ingrediente trovato = GestoreSalvataggio.Catalogo != null
                ? GestoreSalvataggio.Catalogo.TrovaIngrediente(codice)
                : null;

            if (trovato == null)
            {
                Debug.LogWarning($"Ingrediente '{codice}' non presente nel Catalogo.", this);
                continue;
            }

            ingredienti.Add(trovato);
            if (trovato.usaCottura) porzioniCarne++;
        }

        sommaCotture = dati.cotturaCarne * porzioniCarne;
        Incartato = dati.incartato && !Vuoto;
        Aggiorna();
    }
}
