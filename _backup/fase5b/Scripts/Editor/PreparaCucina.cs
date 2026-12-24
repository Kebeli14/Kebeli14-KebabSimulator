using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che si occupa della cucina: crea ingredienti, materiali,
/// prefab e postazioni. Ciò che esiste già non viene ricreato né spostato.
/// </summary>
public static class PreparaCucina
{
    private const string CartellaIngredienti = "Assets/Dati/Ingredienti";
    private const string CartellaMateriali = "Assets/Materiali";
    private const string PercorsoCatalogo = "Assets/Dati/Catalogo.asset";
    private const string PercorsoPiadina = "Assets/Prefab/Piadina.prefab";
    private const string PercorsoCarne = "Assets/Modelli/Carne_Kebab.asset";

    private static Mesh cubo;
    private static Mesh cilindro;

    public static Catalogo Esegui()
    {
        foreach (string cartella in new[] { CartellaIngredienti, CartellaMateriali, "Assets/Prefab", "Assets/Modelli" })
        {
            CreaCartella(cartella);
        }

        cubo = MeshBase(PrimitiveType.Cube);
        cilindro = MeshBase(PrimitiveType.Cylinder);

        Ingrediente carne = CreaIngrediente("carne", "Carne", new Color(0.45f, 0.21f, 0.09f), cubo, new Vector3(0.07f, 0.008f, 0.025f), 12);
        Ingrediente insalata = CreaIngrediente("insalata", "Insalata", new Color(0.35f, 0.65f, 0.2f), cubo, new Vector3(0.06f, 0.006f, 0.03f), 12);
        Ingrediente pomodoro = CreaIngrediente("pomodoro", "Pomodoro", new Color(0.85f, 0.16f, 0.1f), cilindro, new Vector3(0.06f, 0.004f, 0.06f), 6);
        Ingrediente cipolla = CreaIngrediente("cipolla", "Cipolla", new Color(0.72f, 0.5f, 0.75f), cubo, new Vector3(0.05f, 0.006f, 0.008f), 14);
        Ingrediente bianca = CreaIngrediente("salsa_bianca", "Salsa bianca", new Color(0.96f, 0.95f, 0.88f), cilindro, new Vector3(0.035f, 0.003f, 0.035f), 10);
        Ingrediente piccante = CreaIngrediente("salsa_piccante", "Salsa piccante", new Color(0.8f, 0.2f, 0.05f), cilindro, new Vector3(0.035f, 0.003f, 0.035f), 10);

        // Piadine già in scena, poi il prefab per quelle nuove
        foreach (OggettoRaccoglibile o in PiadineInScena()) ConfiguraPiadina(o.gameObject);
        OggettoRaccoglibile piadina = CreaPrefabPiadina();

        PreparaGirarrosto(carne);
        PreparaPostazioni(piadina, new[] { insalata, pomodoro, cipolla }, new[] { bianca, piccante });

        return AggiornaCatalogo(piadina, new[] { carne, insalata, pomodoro, cipolla, bianca, piccante });
    }

    // ---------- Asset ----------

    public static void CreaCartella(string percorso)
    {
        if (AssetDatabase.IsValidFolder(percorso)) return;
        string padre = Path.GetDirectoryName(percorso).Replace('\\', '/');
        CreaCartella(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(percorso));
    }

    public static Mesh MeshBase(PrimitiveType tipo)
    {
        GameObject temporaneo = GameObject.CreatePrimitive(tipo);
        Mesh mesh = temporaneo.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.DestroyImmediate(temporaneo);
        return mesh;
    }

    public static Material CreaMateriale(string nome, Color colore)
    {
        string percorso = $"{CartellaMateriali}/Mat_{nome}.mat";
        Material materiale = AssetDatabase.LoadAssetAtPath<Material>(percorso);
        if (materiale != null) return materiale;

        materiale = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        materiale.SetColor("_BaseColor", colore);
        materiale.SetFloat("_Smoothness", 0.25f);
        AssetDatabase.CreateAsset(materiale, percorso);
        return materiale;
    }

    private static Ingrediente CreaIngrediente(string codice, string nome, Color colore, Mesh mesh, Vector3 misura, int pezzi)
    {
        string percorso = $"{CartellaIngredienti}/{codice}.asset";
        Ingrediente ingrediente = AssetDatabase.LoadAssetAtPath<Ingrediente>(percorso);
        if (ingrediente != null) return ingrediente;

        ingrediente = ScriptableObject.CreateInstance<Ingrediente>();
        ingrediente.codice = codice;
        ingrediente.nome = nome;
        ingrediente.usaCottura = codice == "carne";
        ingrediente.mesh = mesh;
        ingrediente.materiale = CreaMateriale("Ing_" + codice, colore);
        ingrediente.dimensionePezzo = misura;
        ingrediente.pezzi = pezzi;
        AssetDatabase.CreateAsset(ingrediente, percorso);
        return ingrediente;
    }

    private static Catalogo AggiornaCatalogo(OggettoRaccoglibile piadina, Ingrediente[] ingredienti)
    {
        Catalogo catalogo = AssetDatabase.LoadAssetAtPath<Catalogo>(PercorsoCatalogo);
        if (catalogo == null)
        {
            catalogo = ScriptableObject.CreateInstance<Catalogo>();
            AssetDatabase.CreateAsset(catalogo, PercorsoCatalogo);
        }

        if (!catalogo.oggetti.Contains(piadina)) catalogo.oggetti.Add(piadina);
        foreach (Ingrediente i in ingredienti)
        {
            if (!catalogo.ingredienti.Contains(i)) catalogo.ingredienti.Add(i);
        }

        EditorUtility.SetDirty(catalogo);
        return catalogo;
    }

    // ---------- Piadina ----------

    private static IEnumerable<OggettoRaccoglibile> PiadineInScena()
    {
        foreach (Transform t in PreparaScena.Trova<Transform>())
        {
            if (!t.CompareTag("Raccoglibile") || !t.name.StartsWith("Piadina")) continue;

            OggettoRaccoglibile oggetto = t.GetComponent<OggettoRaccoglibile>();
            yield return oggetto != null ? oggetto : Undo.AddComponent<OggettoRaccoglibile>(t.gameObject);
        }
    }

    private static void ConfiguraPiadina(GameObject go)
    {
        PreparaScena.SistemaCollider(go);

        Kebab kebab = go.GetComponent<Kebab>();
        if (kebab == null) kebab = Undo.AddComponent<Kebab>(go);

        Imposta(kebab, "materialeCarta", CreaMateriale("Carta", new Color(0.93f, 0.92f, 0.88f)));

        SerializedObject so = new SerializedObject(go.GetComponent<OggettoRaccoglibile>());
        so.FindProperty("tipo").stringValue = "piadina";
        so.FindProperty("nomeVisualizzato").stringValue = "Piadina";
        so.ApplyModifiedProperties();

        // Cambia il materiale solo se è ancora quello grigio predefinito
        Renderer r = go.GetComponent<Renderer>();
        if (r.sharedMaterial == null || !AssetDatabase.GetAssetPath(r.sharedMaterial).StartsWith("Assets/"))
        {
            Undo.RecordObject(r, "Materiale piadina");
            r.sharedMaterial = CreaMateriale("Piadina", new Color(0.9f, 0.76f, 0.52f));
        }
    }

    private static OggettoRaccoglibile CreaPrefabPiadina()
    {
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoPiadina);
        if (esistente != null) return esistente.GetComponent<OggettoRaccoglibile>();

        GameObject modello = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        modello.name = "Piadina";
        modello.tag = "Raccoglibile";
        modello.transform.localScale = new Vector3(0.5f, 0.025f, 0.35f);
        modello.AddComponent<OggettoRaccoglibile>(); // Aggiunge anche il Rigidbody
        modello.GetComponent<Rigidbody>().collisionDetectionMode = CollisionDetectionMode.Continuous;
        ConfiguraPiadina(modello);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, PercorsoPiadina);
        UnityEngine.Object.DestroyImmediate(modello);
        return prefab.GetComponent<OggettoRaccoglibile>();
    }

    // ---------- Girarrosto ----------

    private static void PreparaGirarrosto(Ingrediente carne)
    {
        Transform oggettoCarne = PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == "Carne_Kebab");
        if (oggettoCarne == null)
        {
            Debug.LogError("Prepara scena: non trovo l'oggetto 'Carne_Kebab'.");
            return;
        }

        if (oggettoCarne.GetComponent<Girarrosto>() != null) return;

        Girarrosto girarrosto = Undo.AddComponent<Girarrosto>(oggettoCarne.gameObject);
        Transform spiedo = PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == "Spiedo");

        SerializedObject so = new SerializedObject(girarrosto);
        so.FindProperty("carne").objectReferenceValue = carne;
        so.FindProperty("id").stringValue = Guid.NewGuid().ToString("N");
        SerializedProperty parti = so.FindProperty("partiRotanti");
        parti.arraySize = 2;
        parti.GetArrayElementAtIndex(0).objectReferenceValue = oggettoCarne;
        parti.GetArrayElementAtIndex(1).objectReferenceValue = spiedo;
        so.ApplyModifiedProperties();

        // Un cilindro liscio non fa vedere la rotazione: usa una forma a fette irregolari
        MeshFilter filtro = oggettoCarne.GetComponent<MeshFilter>();
        Undo.RecordObject(filtro, "Forma della carne");
        filtro.sharedMesh = CreaMeshCarne();
    }

    /// <summary>Fette impilate, più larghe in alto. Stesso ingombro del cilindro di Unity (raggio 0,5, altezza 2).</summary>
    private static Mesh CreaMeshCarne()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PercorsoCarne);
        if (mesh != null) return mesh;

        const int fette = 20;
        const int lati = 32;
        System.Random casuale = new System.Random(7);
        List<Vector3> vertici = new List<Vector3>();
        List<int> triangoli = new List<int>();

        // Ogni fetta ha due anelli: bordo largo e rientranza verso la fetta successiva
        for (int f = 0; f < fette; f++)
        {
            float altezza = (float)f / (fette - 1);
            float raggio = Mathf.Lerp(0.34f, 0.46f, altezza) + (float)casuale.NextDouble() * 0.03f;
            float fase = (float)casuale.NextDouble() * Mathf.PI * 2f;

            for (int anello = 0; anello < 2; anello++)
            {
                float y = -1f + 2f * (f * 2 + anello) / (fette * 2 - 1);
                float stretta = anello == 0 ? 1f : 0.9f;

                for (int l = 0; l < lati; l++)
                {
                    float angolo = Mathf.PI * 2f * l / lati;
                    float onda = 1f + 0.05f * Mathf.Sin(angolo * 3f + fase) + 0.03f * Mathf.Sin(angolo * 7f + fase * 2f);
                    float r = Mathf.Min(raggio * stretta * onda, 0.5f);
                    vertici.Add(new Vector3(Mathf.Cos(angolo) * r, y, Mathf.Sin(angolo) * r));
                }
            }
        }

        int anelli = fette * 2;
        for (int a = 0; a < anelli - 1; a++)
        {
            for (int l = 0; l < lati; l++)
            {
                int qui = a * lati + l;
                int accanto = a * lati + (l + 1) % lati;
                triangoli.AddRange(new[] { qui, qui + lati, accanto, accanto, qui + lati, accanto + lati });
            }
        }

        // Chiude sotto e sopra
        int centroSotto = vertici.Count;
        vertici.Add(new Vector3(0f, -1f, 0f));
        int centroSopra = vertici.Count;
        vertici.Add(new Vector3(0f, 1f, 0f));
        int ultimo = (anelli - 1) * lati;
        for (int l = 0; l < lati; l++)
        {
            int dopo = (l + 1) % lati;
            triangoli.AddRange(new[] { centroSotto, l, dopo, centroSopra, ultimo + dopo, ultimo + l });
        }

        mesh = new Mesh { name = "Carne_Kebab" };
        mesh.SetVertices(vertici);
        mesh.SetTriangles(triangoli, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, PercorsoCarne);
        return mesh;
    }

    // ---------- Postazioni ----------

    private static void PreparaPostazioni(OggettoRaccoglibile piadina, Ingrediente[] vaschette, Ingrediente[] salse)
    {
        if (PreparaScena.Trova<Transform>().Any(t => t.name == "Postazioni")) return;

        GameObject gruppo = new GameObject("Postazioni");
        Undo.RegisterCreatedObjectUndo(gruppo, "Crea postazioni");

        // Tutto è disposto rispetto al centro del piano del bancone
        Bounds bancone = IngombroBancone();
        Vector3 piano = new Vector3(bancone.center.x, bancone.max.y, bancone.center.z);
        Material metallo = CreaMateriale("Metallo", new Color(0.62f, 0.64f, 0.66f));
        Material impasto = CreaMateriale("Piadina", new Color(0.9f, 0.76f, 0.52f));

        float x = -0.7f;
        foreach (Ingrediente i in vaschette)
        {
            Transform t = CreaPostazione("Vaschetta " + i.nome, gruppo, piano + new Vector3(x, 0f, -0.34f), new Vector3(0.3f, 0.12f, 0.24f));
            AggiungiForma(t, cubo, metallo, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.1f, 0.24f));
            AggiungiForma(t, cubo, i.materiale, new Vector3(0f, 0.1f, 0f), new Vector3(0.26f, 0.03f, 0.2f));
            Imposta(t.gameObject.AddComponent<DistributoreIngrediente>(), "ingrediente", i);
            x += 0.35f;
        }

        foreach (Ingrediente i in salse)
        {
            Transform t = CreaPostazione("Bottiglia " + i.nome, gruppo, piano + new Vector3(x, 0f, -0.34f), new Vector3(0.1f, 0.27f, 0.1f));
            AggiungiForma(t, cilindro, i.materiale, new Vector3(0f, 0.1f, 0f), new Vector3(0.09f, 0.1f, 0.09f));
            AggiungiForma(t, cilindro, i.materiale, new Vector3(0f, 0.235f, 0f), new Vector3(0.03f, 0.035f, 0.03f));
            Imposta(t.gameObject.AddComponent<DistributoreIngrediente>(), "ingrediente", i);
            x += 0.2f;
        }

        Transform pila = CreaPostazione("Pila piadine", gruppo, piano + new Vector3(-1.15f, 0f, 0.1f), new Vector3(0.5f, 0.18f, 0.35f));
        for (int n = 0; n < 6; n++)
        {
            AggiungiForma(pila, cilindro, impasto, new Vector3(0f, 0.013f + n * 0.03f, 0f), new Vector3(0.5f, 0.012f, 0.35f));
        }
        Imposta(pila.gameObject.AddComponent<PilaPiadine>(), "prefabPiadina", piadina);

        Transform rotolo = CreaPostazione("Rotolo carta", gruppo, piano + new Vector3(1.15f, 0f, 0.1f), new Vector3(0.36f, 0.14f, 0.14f));
        AggiungiForma(rotolo, cilindro, CreaMateriale("Carta", new Color(0.93f, 0.92f, 0.88f)), new Vector3(0f, 0.07f, 0f), new Vector3(0.14f, 0.18f, 0.14f))
            .localRotation = Quaternion.Euler(0f, 0f, 90f);
        rotolo.gameObject.AddComponent<RotoloCarta>();

        // A terra, di fianco al mobile del girarrosto
        Transform cestino = CreaPostazione("Cestino", gruppo, new Vector3(piano.x + 1.1f, 0f, piano.z + 2f), new Vector3(0.4f, 0.7f, 0.4f));
        AggiungiForma(cestino, cilindro, CreaMateriale("Cestino", new Color(0.2f, 0.22f, 0.24f)), new Vector3(0f, 0.35f, 0f), new Vector3(0.4f, 0.35f, 0.4f));
        cestino.gameObject.AddComponent<Cestino>();
    }

    public static Bounds IngombroBancone()
    {
        Transform bancone = PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == "Bancone" || t.name == "Cube");
        if (bancone == null || !bancone.TryGetComponent(out Renderer r))
        {
            Debug.LogWarning("Prepara scena: bancone non trovato, uso la posizione predefinita.");
            return new Bounds(new Vector3(0f, 0.5f, 4f), new Vector3(3f, 1f, 1f));
        }

        return r.bounds;
    }

    /// <summary>Oggetto con un solo collider a scatola, appoggiato sul punto indicato.</summary>
    private static Transform CreaPostazione(string nome, GameObject gruppo, Vector3 posizione, Vector3 misura)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(gruppo.transform, false);
        go.transform.position = posizione;

        BoxCollider scatola = go.AddComponent<BoxCollider>();
        scatola.size = misura;
        scatola.center = new Vector3(0f, misura.y / 2f, 0f);
        return go.transform;
    }

    public static Transform AggiungiForma(Transform padre, Mesh mesh, Material materiale, Vector3 posizione, Vector3 scala)
    {
        GameObject go = new GameObject("Forma");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posizione;
        go.transform.localScale = scala;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
        return go.transform;
    }

    public static void Imposta(Component componente, string campo, string valore)
    {
        SerializedObject so = new SerializedObject(componente);
        so.FindProperty(campo).stringValue = valore;
        so.ApplyModifiedProperties();
    }

    public static void Imposta(Component componente, string campo, UnityEngine.Object valore)
    {
        SerializedObject so = new SerializedObject(componente);
        so.FindProperty(campo).objectReferenceValue = valore;
        so.ApplyModifiedProperties();
    }
}
