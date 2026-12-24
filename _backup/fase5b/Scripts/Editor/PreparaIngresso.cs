using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Parte di "Prepara scena" che chiude il lato strada del locale: facciata con
/// vetrine e porta a due ante. Toglie anche il vecchio cartello sul muro.
/// </summary>
public static class PreparaIngresso
{
    private const float LarghezzaPorta = 2f;
    private const float AltezzaPorta = 2.4f;
    private const float Davanzale = 0.7f;
    private const float Spessore = 0.2f;
    private const float Telaio = 0.1f;

    private static Mesh cubo;

    public static void Esegui(GestoreGiornata giornata)
    {
        Transform cartello = PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == "Cartello apertura");
        if (cartello != null) Undo.DestroyObjectImmediate(cartello.gameObject);

        if (PreparaScena.Trova<PortaLocale>().Any()) return;

        PlayerMovement giocatore = PreparaScena.Trova<PlayerMovement>().FirstOrDefault();
        if (giocatore == null || !Ingombro("Muro_Sinistra", out Bounds sinistra) || !Ingombro("Muro_Destra", out Bounds destra)
            || !Ingombro("Soffitto", out Bounds soffitto))
        {
            Debug.LogError("Prepara scena: per creare l'ingresso servono giocatore, Muro_Sinistra, Muro_Destra e Soffitto.");
            return;
        }

        cubo = PreparaCucina.MeshBase(PrimitiveType.Cube);
        float z = sinistra.min.z + Spessore / 2f;
        float daX = sinistra.max.x;
        float aX = destra.min.x;
        float centroX = (daX + aX) / 2f;

        GameObject facciata = new GameObject("Facciata");
        Undo.RegisterCreatedObjectUndo(facciata, "Crea facciata");
        CreaMuriEVetrine(facciata.transform, daX, aX, centroX, soffitto.min.y, z);
        CreaPorta(facciata.transform, new Vector3(centroX, 0f, z), giornata, giocatore.GetComponent<CharacterController>());
    }

    public static bool Ingombro(string nome, out Bounds ingombro)
    {
        ingombro = default;
        Transform t = PreparaScena.Trova<Transform>().FirstOrDefault(x => x.name == nome);
        if (t == null || !t.TryGetComponent(out Renderer r)) return false;
        ingombro = r.bounds;
        return true;
    }

    // ---------- Facciata ----------

    private static void CreaMuriEVetrine(Transform padre, float daX, float aX, float centroX, float cima, float z)
    {
        Material muro = PreparaCucina.CreaMateriale("Muri", new Color(1f, 0.85f, 0.85f));
        Material scuro = MaterialeTelaio();
        Material vetro = MaterialeVetro();

        float altoVetrina = AltezzaPorta + Telaio;
        float mezzaPorta = LarghezzaPorta / 2f + Telaio;

        // Fascia sopra porta e vetrine
        Blocco(padre, "Muro sopra", muro, new Vector3(daX, altoVetrina, z), new Vector3(aX, cima, z), Spessore);

        foreach (float lato in new[] { -1f, 1f })
        {
            float a = centroX + lato * mezzaPorta;
            float b = lato < 0f ? daX : aX;
            float min = Mathf.Min(a, b);
            float max = Mathf.Max(a, b);
            float meta = (min + max) / 2f;

            Blocco(padre, "Muro sotto", muro, new Vector3(min, 0f, z), new Vector3(max, Davanzale, z), Spessore);
            GameObject lastra = Blocco(padre, "Vetrina", vetro, new Vector3(min, Davanzale, z), new Vector3(max, altoVetrina, z), 0.03f);
            lastra.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; // Lascia entrare la luce

            // Profili della vetrina
            Blocco(padre, "Profilo", scuro, new Vector3(min, Davanzale, z), new Vector3(max, Davanzale + 0.06f, z), 0.12f);
            Blocco(padre, "Profilo", scuro, new Vector3(min, altoVetrina - 0.06f, z), new Vector3(max, altoVetrina, z), 0.12f);
            Blocco(padre, "Profilo", scuro, new Vector3(meta - 0.03f, Davanzale, z), new Vector3(meta + 0.03f, altoVetrina, z), 0.12f);
        }
    }

    // ---------- Porta ----------

    private static void CreaPorta(Transform padre, Vector3 posizione, GestoreGiornata giornata, CharacterController giocatore)
    {
        GameObject porta = new GameObject("Porta ingresso");
        porta.transform.SetParent(padre, false);
        porta.transform.position = posizione;
        Transform t = porta.transform;
        Material scuro = MaterialeTelaio();

        // Telaio fisso, in coordinate della porta
        float m = LarghezzaPorta / 2f;
        Blocco(t, "Stipite", scuro, new Vector3(-m - Telaio, 0f, 0f), new Vector3(-m, AltezzaPorta, 0f), Spessore);
        Blocco(t, "Stipite", scuro, new Vector3(m, 0f, 0f), new Vector3(m + Telaio, AltezzaPorta, 0f), Spessore);
        Blocco(t, "Architrave", scuro, new Vector3(-m - Telaio, AltezzaPorta, 0f), new Vector3(m + Telaio, AltezzaPorta + Telaio, 0f), Spessore);

        Transform sinistra = CreaAnta(t, "Anta sinistra", -m, 1f);
        Transform destra = CreaAnta(t, "Anta destra", m, -1f);

        // Targa al centro dell'anta destra, leggibile da entrambi i lati
        Transform targa = PreparaCucina.AggiungiForma(destra, cubo, PreparaCucina.CreaMateriale("Cartello", Color.white),
            new Vector3(-m / 2f, 1.55f, 0f), new Vector3(0.46f, 0.18f, 0.05f));
        targa.name = "Targa";
        Text fuori = CreaScritta(destra, new Vector3(-m / 2f, 1.55f, -0.027f), Quaternion.identity, new Vector2(460f, 180f), 90, "CHIUSO");
        Text dentro = CreaScritta(destra, new Vector3(-m / 2f, 1.55f, 0.027f), Quaternion.Euler(0f, 180f, 0f), new Vector2(460f, 180f), 90, "CHIUSO");

        PortaLocale componente = porta.AddComponent<PortaLocale>();
        PreparaCucina.Imposta(componente, "giornata", giornata);
        PreparaCucina.Imposta(componente, "clienti", giornata.GetComponent<GestoreClienti>());
        PreparaCucina.Imposta(componente, "giocatore", giocatore);
        PreparaCucina.Imposta(componente, "antaSinistra", sinistra);
        PreparaCucina.Imposta(componente, "antaDestra", destra);
        PreparaCucina.Imposta(componente, "targa", targa.GetComponent<Renderer>());

        SerializedObject so = new SerializedObject(componente);
        SerializedProperty scritte = so.FindProperty("scritte");
        scritte.arraySize = 2;
        scritte.GetArrayElementAtIndex(0).objectReferenceValue = fuori;
        scritte.GetArrayElementAtIndex(1).objectReferenceValue = dentro;
        so.ApplyModifiedProperties();
    }

    /// <summary>L'origine è sul cardine; verso indica da che parte si estende l'anta.</summary>
    private static Transform CreaAnta(Transform porta, string nome, float cardineX, float verso)
    {
        Transform anta = new GameObject(nome).transform;
        anta.SetParent(porta, false);
        anta.localPosition = new Vector3(cardineX, 0f, 0f);

        float larga = LarghezzaPorta / 2f - 0.01f;
        float centro = verso * larga / 2f;
        const float basso = 0.02f;
        const float alto = AltezzaPorta - 0.02f;
        const float bordo = 0.07f;
        float altezza = alto - basso;
        float meta = (alto + basso) / 2f;
        Material scuro = MaterialeTelaio();

        // Un solo collider per tutta l'anta: serve per mirarla con E
        BoxCollider scatola = anta.gameObject.AddComponent<BoxCollider>();
        scatola.center = new Vector3(centro, meta, 0f);
        scatola.size = new Vector3(larga, altezza, 0.05f);

        Transform vetro = PreparaCucina.AggiungiForma(anta, cubo, MaterialeVetro(), new Vector3(centro, meta, 0f), new Vector3(larga - bordo, altezza - bordo, 0.02f));
        vetro.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        PreparaCucina.AggiungiForma(anta, cubo, scuro, new Vector3(centro, basso + 0.1f, 0f), new Vector3(larga, 0.2f, 0.05f));
        PreparaCucina.AggiungiForma(anta, cubo, scuro, new Vector3(centro, alto - bordo / 2f, 0f), new Vector3(larga, bordo, 0.05f));
        PreparaCucina.AggiungiForma(anta, cubo, scuro, new Vector3(verso * bordo / 2f, meta, 0f), new Vector3(bordo, altezza, 0.05f));
        PreparaCucina.AggiungiForma(anta, cubo, scuro, new Vector3(verso * (larga - bordo / 2f), meta, 0f), new Vector3(bordo, altezza, 0.05f));

        // Maniglione su entrambi i lati
        Material metallo = PreparaCucina.CreaMateriale("Metallo", new Color(0.62f, 0.64f, 0.66f));
        PreparaCucina.AggiungiForma(anta, cubo, metallo, new Vector3(verso * (larga - 0.13f), 1.05f, 0f), new Vector3(0.03f, 0.5f, 0.13f));
        return anta;
    }

    /// <summary>Scritta nel mondo 3D. Misura e carattere sono in millimetri.</summary>
    public static Text CreaScritta(Transform padre, Vector3 posizione, Quaternion rotazione, Vector2 misura, int carattere, string contenuto)
    {
        GameObject tela = new GameObject("Scritta", typeof(RectTransform));
        tela.transform.SetParent(padre, false);
        Canvas canvas = tela.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform rect = tela.GetComponent<RectTransform>();
        rect.sizeDelta = misura;
        rect.localPosition = posizione;
        rect.localRotation = rotazione;
        rect.localScale = Vector3.one * 0.001f; // 1 pixel = 1 millimetro

        Text testo = tela.AddComponent<Text>();
        testo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        testo.fontSize = carattere;
        testo.fontStyle = FontStyle.Bold;
        testo.alignment = TextAnchor.MiddleCenter;
        testo.color = Color.white;
        testo.raycastTarget = false;
        testo.text = contenuto;
        return testo;
    }

    // ---------- Utilità ----------

    /// <summary>Blocco con collider tra due angoli opposti, nelle coordinate del padre.</summary>
    private static GameObject Blocco(Transform padre, string nome, Material materiale, Vector3 da, Vector3 a, float spessore)
    {
        Vector3 misura = new Vector3(a.x - da.x, a.y - da.y, spessore);
        Transform t = PreparaCucina.AggiungiForma(padre, cubo, materiale, (da + a) * 0.5f, misura);
        t.name = nome;
        t.gameObject.AddComponent<BoxCollider>();
        return t.gameObject;
    }

    private static Material MaterialeTelaio() => PreparaCucina.CreaMateriale("Telaio", new Color(0.13f, 0.14f, 0.15f));

    private static Material MaterialeVetro()
    {
        Material vetro = PreparaCucina.CreaMateriale("Vetro", new Color(0.75f, 0.88f, 0.92f, 0.18f));

        vetro.SetFloat("_Smoothness", 0.9f);
        return RendiTrasparente(vetro);
    }

    /// <summary>Applica le impostazioni che l'Inspector di URP usa scegliendo "Transparent".</summary>
    public static Material RendiTrasparente(Material materiale)
    {
        materiale.SetFloat("_Surface", 1f);
        materiale.SetFloat("_Blend", 0f);
        materiale.SetFloat("_BlendModePreserveSpecular", 0f);
        materiale.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        materiale.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        materiale.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        materiale.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        materiale.SetFloat("_ZWrite", 0f);
        materiale.SetOverrideTag("RenderType", "Transparent");
        materiale.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        materiale.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(materiale);
        return materiale;
    }
}
