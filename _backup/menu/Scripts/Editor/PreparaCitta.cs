using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che costruisce la strada: palazzi, lampioni, alberi, traffico,
/// giardino e luce che cambia con l'ora. Si crea una volta sola, dentro l'oggetto "Citta".
/// </summary>
public static class PreparaCitta
{
    private const string Nome = "Citta";
    private const string PercorsoForme = "Assets/Modelli/Citta.asset";
    private const string PercorsoAuto = "Assets/Prefab/Auto.prefab";
    private const int IgnoraRaggi = 2; // Layer "Ignore Raycast": ferma il giocatore ma non conta per i percorsi

    public static void Esegui()
    {
        if (PreparaScena.Trova<Transform>().Any(t => t.name == Nome && t.parent == null)) return;

        // Il vecchio piano grigio coprirebbe la strada, che è più bassa del marciapiede
        Transform piano = Cerca("Plane");
        if (piano != null)
        {
            Undo.RecordObject(piano.gameObject, "Nascondi piano");
            piano.gameObject.SetActive(false);
        }

        Transform citta = new GameObject(Nome).transform;
        Undo.RegisterCreatedObjectUndo(citta.gameObject, "Crea città");

        GameObject prato = CreaBlocchi(citta);
        CreaLimiti(citta);

        Transform insegna = PreparaIngresso.CreaScritta(citta, new Vector3(0f, 3.33f, -5.15f), Quaternion.identity, new Vector2(2400f, 500f), 340, "KEBAB").transform;
        insegna.localScale *= 3.4f;
        insegna.GetComponent<UnityEngine.UI.Text>().color = new Color(1f, 0.93f, 0.75f);

        CreaLampioniEAlberi(citta);
        CreaTraffico(citta);
        CreaGiardino(citta, prato);
        ImpostaPercorsi(citta);
    }

    private static Transform Cerca(string nome) => PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == nome);

    // ---------- Palazzi e terreno ----------

    private static GameObject CreaBlocchi(Transform citta)
    {
        AssetDatabase.DeleteAsset(PercorsoForme);
        Dictionary<string, Mesh> forme = new Dictionary<string, Mesh>();
        Transform gruppo = Gruppo(citta, "Palazzi e strada");
        GameObject prato = null;

        foreach (ModelloCitta.Blocco b in ModelloCitta.Blocchi())
        {
            string chiave = $"{b.misura.x:0.###} {b.misura.y:0.###} {b.misura.z:0.###} {b.tegolaU:0.###} {b.tegolaV:0.###}";
            if (!forme.TryGetValue(chiave, out Mesh mesh))
            {
                mesh = CreaForma(b, chiave, forme.Count == 0);
                forme.Add(chiave, mesh);
            }

            Transform t = PreparaCucina.AggiungiForma(gruppo, mesh, Materiale(b.materiale), b.centro, Vector3.one);
            t.name = b.materiale;
            if (b.solido) t.gameObject.AddComponent<BoxCollider>().size = b.misura;
            Statico(t.gameObject);
            if (b.materiale == "giardino_prato") prato = t.gameObject;
        }
        return prato;
    }

    private static Mesh CreaForma(ModelloCitta.Blocco b, string nome, bool prima)
    {
        List<Vector3> vertici = new List<Vector3>();
        List<float[]> uv = new List<float[]>();
        List<int> triangoli = new List<int>();
        ModelloCitta.CreaScatola(b.misura, b.tegolaU, b.tegolaV, vertici, uv, triangoli);

        Mesh mesh = new Mesh { name = nome };
        mesh.SetVertices(vertici);
        mesh.SetUVs(0, uv.Select(p => new Vector2(p[0], p[1])).ToList());
        mesh.SetTriangles(triangoli, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        if (prima) AssetDatabase.CreateAsset(mesh, PercorsoForme);
        else AssetDatabase.AddObjectToAsset(mesh, PercorsoForme);
        return mesh;
    }

    /// <summary>I nomi minuscoli sono texture in Assets/Texture, gli altri colori semplici.</summary>
    private static Material Materiale(string nome)
    {
        if (!char.IsLower(nome[0])) return PreparaCucina.CreaMateriale(nome, ModelloArredi.ColoreMateriale(nome));

        Material m = PreparaCucina.CreaMateriale("Citta " + nome, Color.white);
        if (m.GetTexture("_BaseMap") != null) return m;

        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Texture/{nome}.png");
        if (t == null) Debug.LogWarning($"Prepara scena: manca la texture Assets/Texture/{nome}.png");
        m.SetTexture("_BaseMap", t);
        m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Transform Gruppo(Transform padre, string nome)
    {
        Transform t = new GameObject(nome).transform;
        t.SetParent(padre, false);
        return t;
    }

    /// <summary>Unity unisce il disegno degli oggetti fermi: con tanti pezzi fa molta differenza.</summary>
    private static void Statico(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

    /// <summary>Muri invisibili ai due capi della strada.</summary>
    private static void CreaLimiti(Transform citta)
    {
        foreach (float s in new[] { -1f, 1f })
        {
            GameObject go = Gruppo(citta, "Limite strada").gameObject;
            go.layer = IgnoraRaggi;
            go.transform.position = new Vector3(s * (ModelloCitta.FineVisibile - 1f), 3f, -11.5f);
            go.AddComponent<BoxCollider>().size = new Vector3(0.5f, 8f, 14f);
        }
    }

    // ---------- Lampioni e alberi ----------

    private static void CreaLampioniEAlberi(Transform citta)
    {
        Transform gruppo = Gruppo(citta, "Lampioni");
        List<Light> luci = new List<Light>();
        List<Renderer> globi = new List<Renderer>();
        foreach (float x in ModelloCitta.LampioniVicini) CreaLampione(gruppo, new Vector3(x, 0f, -7.85f), 0f, luci, globi);
        foreach (float x in ModelloCitta.LampioniLontani) CreaLampione(gruppo, new Vector3(x, 0f, -15.7f), 180f, luci, globi);

        Transform alberi = Gruppo(citta, "Alberi");
        foreach (float x in ModelloCitta.AlberiVicini) CreaAlbero(alberi, new Vector3(x, 0f, -7.55f));
        foreach (float x in ModelloCitta.AlberiLontani) CreaAlbero(alberi, new Vector3(x, 0f, -15.95f));

        Light sole = PreparaScena.Trova<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (sole == null)
        {
            Debug.LogWarning("Prepara scena: manca la luce direzionale, l'ora del giorno non cambierà.");
            return;
        }

        CicloGiorno ciclo = citta.gameObject.AddComponent<CicloGiorno>();
        PreparaCucina.Imposta(ciclo, "giornata", PreparaScena.Trova<GestoreGiornata>().First());
        PreparaCucina.Imposta(ciclo, "sole", sole);
        PreparaNegozio.ImpostaElenco(ciclo, "lampioni", luci.ToArray());
        PreparaNegozio.ImpostaElenco(ciclo, "globi", globi.ToArray());
    }

    private static void CreaLampione(Transform padre, Vector3 posizione, float giro, List<Light> luci, List<Renderer> globi)
    {
        Transform t = Gruppo(padre, "Lampione");
        t.position = posizione;
        t.rotation = Quaternion.Euler(0f, giro, 0f);
        globi.AddRange(PreparaArredi.AggiungiPezzi(t, ModelloCitta.Lampione(), true));

        Transform luce = Gruppo(t, "Luce");
        luce.localPosition = new Vector3(0f, 3.8f, -0.7f);
        Light l = luce.gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.83f, 0.58f);
        l.range = 10f;
        l.intensity = 14f;
        l.shadows = LightShadows.None; // Undici luci con ombre rallenterebbero il gioco
        luci.Add(l);
    }

    private static void CreaAlbero(Transform padre, Vector3 posizione)
    {
        Transform t = Gruppo(padre, "Albero");
        t.position = posizione;
        t.rotation = Quaternion.Euler(0f, posizione.x * 53f, 0f); // Così non sono tutti uguali
        PreparaArredi.AggiungiPezzi(t, ModelloCitta.Albero(), true);
        foreach (Transform pezzo in t) Statico(pezzo.gameObject);
    }

    // ---------- Traffico ----------

    private static Automobile CreaPrefabAuto()
    {
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoAuto);
        if (esistente != null) return esistente.GetComponent<Automobile>();

        GameObject modello = new GameObject("Auto");
        List<Renderer> carrozzeria = PreparaArredi.AggiungiPezzi(modello.transform, ModelloCitta.Auto(), true);
        PreparaNegozio.ImpostaElenco(modello.AddComponent<Automobile>(), "carrozzeria", carrozzeria.ToArray());

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, PercorsoAuto);
        Object.DestroyImmediate(modello);
        return prefab.GetComponent<Automobile>();
    }

    private static void CreaTraffico(Transform citta)
    {
        Automobile prefab = CreaPrefabAuto();

        // In Italia si guida a destra: la corsia vicina al locale va verso -X
        Transform vicina = Gruppo(citta, "Corsia vicina");
        vicina.position = new Vector3(36f, ModelloCitta.QuotaStrada, ModelloCitta.CorsiaVicina);
        vicina.rotation = Quaternion.Euler(0f, -90f, 0f);
        Transform lontana = Gruppo(citta, "Corsia lontana");
        lontana.position = new Vector3(-36f, ModelloCitta.QuotaStrada, ModelloCitta.CorsiaLontana);
        lontana.rotation = Quaternion.Euler(0f, 90f, 0f);

        Traffico traffico = Gruppo(citta, "Traffico").gameObject.AddComponent<Traffico>();
        PreparaCucina.Imposta(traffico, "prefab", prefab);
        PreparaCucina.Imposta(traffico, "giocatore", PreparaScena.Trova<PlayerMovement>().First().transform);
        PreparaNegozio.ImpostaElenco(traffico, "corsie", new Object[] { vicina, lontana });

        // Auto ferme nel parcheggio dall'altra parte
        Transform parcheggio = Gruppo(citta, "Parcheggio");
        foreach (float x in new[] { -4f, 1.6f, 13f, 24f })
        {
            GameObject ferma = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            ferma.transform.SetParent(parcheggio, false);
            ferma.transform.position = new Vector3(x, ModelloCitta.QuotaStrada, ModelloCitta.Parcheggio);
            ferma.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        }
    }

    // ---------- Giardino ----------

    private static void CreaGiardino(Transform citta, GameObject prato)
    {
        GameObject partita = PreparaScena.Trova<GestoreGiornata>().First().gameObject;
        Transform giardino = Gruppo(citta, "Giardino");
        Transform bloccato = Gruppo(giardino, "Da comprare");
        Transform sbloccato = Gruppo(giardino, "Comprato");

        float z = ModelloCitta.GiardinoMin.z + 0.2f;
        float mezzo = ModelloCitta.CancelloLargo / 2f;
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 cardine = new Vector3(ModelloCitta.CancelloX + s * mezzo, 0f, z);
            CreaAnta(bloccato, cardine, -s, 0f);
            CreaAnta(sbloccato, cardine, -s, s * 100f); // Aperte verso l'interno
        }

        // Cartello sul cancello chiuso
        Vector3 cartello = new Vector3(ModelloCitta.CancelloX, 0.95f, z - 0.09f);
        ModelloArredi.Scheda tavola = new ModelloArredi.Scheda().Cubo("Carta", 0f, 0f, 0f, 1.3f, 0.55f, 0.03f);
        Transform t = Gruppo(bloccato, "Cartello");
        t.position = cartello;
        PreparaArredi.AggiungiPezzi(t, tavola, true);
        UnityEngine.UI.Text scritta = PreparaIngresso.CreaScritta(t, new Vector3(0f, 0f, -0.018f), Quaternion.identity, new Vector2(1250f, 520f), 170, "GIARDINO\nIN VENDITA");
        scritta.color = new Color(0.55f, 0.1f, 0.08f);

        CreaErbacce(bloccato);

        AreaArredabile area = prato.AddComponent<AreaArredabile>();
        Transform pavimento = Cerca("Pavimento locale");
        if (pavimento != null && pavimento.GetComponent<AreaArredabile>() == null) Undo.AddComponent<AreaArredabile>(pavimento.gameObject);

        Giardino g = giardino.gameObject.AddComponent<Giardino>();
        PreparaCucina.Imposta(g, "portafoglio", partita.GetComponent<Portafoglio>());
        PreparaCucina.Imposta(g, "navigazione", partita.GetComponent<NavigazioneLocale>());
        PreparaCucina.Imposta(g, "area", area);
        PreparaCucina.Imposta(g, "bloccato", bloccato.gameObject);
        PreparaCucina.Imposta(g, "sbloccato", sbloccato.gameObject);
        sbloccato.gameObject.SetActive(false);
    }

    private static void CreaAnta(Transform padre, Vector3 cardine, float verso, float giro)
    {
        Transform t = Gruppo(padre, "Anta");
        t.position = cardine;
        t.rotation = Quaternion.Euler(0f, giro, 0f);
        PreparaArredi.AggiungiPezzi(t, ModelloCitta.AntaCancello(verso), true);
    }

    /// <summary>Ciuffi alti sparsi: stessa forma dell'insalata, solo molto più grande.</summary>
    private static void CreaErbacce(Transform padre)
    {
        Mesh ciuffo = AssetDatabase.LoadAllAssetsAtPath("Assets/Modelli/Cibo.asset").OfType<Mesh>().FirstOrDefault(m => m.name == "Pezzo insalata");
        if (ciuffo == null) return;

        Material[] verdi =
        {
            PreparaCucina.CreaMateriale("Erbaccia scura", new Color(0.24f, 0.38f, 0.12f)),
            PreparaCucina.CreaMateriale("Erbaccia secca", new Color(0.52f, 0.5f, 0.22f))
        };
        System.Random caso = new System.Random(4);
        for (int i = 0; i < 45; i++)
        {
            float x = Mathf.Lerp(ModelloCitta.GiardinoMin.x + 0.6f, ModelloCitta.GiardinoMax.x - 0.6f, (float)caso.NextDouble());
            float z = Mathf.Lerp(ModelloCitta.GiardinoMin.z + 1f, ModelloCitta.GiardinoMax.z - 0.6f, (float)caso.NextDouble());
            float grande = 7f + (float)caso.NextDouble() * 7f;
            Transform t = PreparaCucina.AggiungiForma(padre, ciuffo, verdi[0], new Vector3(x, 0.12f, z), new Vector3(grande, grande * 1.6f, grande));
            t.localRotation = Quaternion.Euler(0f, (float)caso.NextDouble() * 360f, 0f);
            t.GetComponent<MeshRenderer>().sharedMaterials = verdi;
            t.name = "Erbaccia";
        }
    }

    // ---------- Percorsi ----------

    private static void ImpostaPercorsi(Transform citta)
    {
        // I clienti ora arrivano dai due capi del marciapiede, nascosti sotto i portici
        const float capo = 35.4f;
        MettiPunto(Cerca("Strada sinistra"), -capo);
        MettiPunto(Cerca("Strada destra"), capo);

        Transform a = Gruppo(citta, "Marciapiede di fronte A");
        Transform b = Gruppo(citta, "Marciapiede di fronte B");
        a.position = new Vector3(-capo, 0f, ModelloCitta.MarciapiedeLontano);
        b.position = new Vector3(capo, 0f, ModelloCitta.MarciapiedeLontano);
        PreparaNegozio.ImpostaElenco(PreparaScena.Trova<GestoreClienti>().First(), "stradaLontana", new Object[] { a, b });

        SerializedObject so = new SerializedObject(PreparaScena.Trova<NavigazioneLocale>().First());
        so.FindProperty("dimensioneArea").vector3Value = new Vector3(76f, 10f, 44f);
        so.ApplyModifiedProperties();
    }

    private static void MettiPunto(Transform punto, float x)
    {
        if (punto == null) return;
        Undo.RecordObject(punto, "Sposta punto strada");
        punto.position = new Vector3(x, 0f, ModelloCitta.MarciapiedeVicino);
    }
}
