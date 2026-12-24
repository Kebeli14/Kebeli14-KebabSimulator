using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Parte di "Prepara scena" che trasforma il bancone in un banco frigo con le vaschette
/// incassate, dà una forma vera agli ingredienti e aggiunge l'interruttore ai girarrosti.
/// </summary>
public static class PreparaFrigo
{
    private const string PercorsoForme = "Assets/Modelli/Cibo.asset";
    private const string NomeFrigo = "Banco frigo";
    private const string NomeRiscaldatore = "Riscaldatore";

    public static void Esegui(Catalogo catalogo)
    {
        foreach (Ingrediente i in catalogo.ingredienti) AggiornaPezzi(i);
        CreaBancoFrigo();
        AggiungiInterruttori(catalogo);
    }

    // ---------- Forme e colori ----------

    private static Mesh CreaForma(string nome, Func<ModelloCibo> crea)
    {
        Mesh esistente = AssetDatabase.LoadAllAssetsAtPath(PercorsoForme).OfType<Mesh>().FirstOrDefault(m => m.name == nome);
        if (esistente != null) return esistente;

        ModelloCibo modello = crea();
        Mesh mesh = new Mesh { name = nome };
        mesh.SetVertices(modello.vertici);
        mesh.subMeshCount = modello.gruppi.Count;
        for (int g = 0; g < modello.gruppi.Count; g++) mesh.SetTriangles(modello.gruppi[g], g);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (AssetDatabase.LoadAssetAtPath<Object>(PercorsoForme) == null) AssetDatabase.CreateAsset(mesh, PercorsoForme);
        else AssetDatabase.AddObjectToAsset(mesh, PercorsoForme);
        return mesh;
    }

    /// <summary>Colori nello stesso ordine dei gruppi di ModelloCibo. mucchio aggiunge il riempimento.</summary>
    private static Material[] Colori(string codice, bool mucchio)
    {
        List<Material> m = new List<Material>();
        switch (codice)
        {
            case "insalata":
                m.Add(Colore("Insalata scura", 0.36f, 0.62f, 0.18f));
                m.Add(Colore("Insalata chiara", 0.62f, 0.78f, 0.36f));
                if (mucchio) m.Add(Colore("Insalata fondo", 0.25f, 0.45f, 0.14f));
                break;
            case "pomodoro":
                m.Add(Colore("Pomodoro buccia", 0.82f, 0.12f, 0.07f));
                m.Add(Colore("Pomodoro polpa", 0.93f, 0.36f, 0.25f));
                m.Add(Colore("Pomodoro semi", 0.97f, 0.72f, 0.38f));
                if (mucchio) m.Add(Colore("Pomodoro fondo", 0.7f, 0.12f, 0.08f));
                break;
            case "cipolla":
                m.Add(Colore("Cipolla bianca", 0.95f, 0.91f, 0.94f));
                m.Add(Colore("Cipolla viola", 0.55f, 0.2f, 0.45f));
                if (mucchio) m.Add(Colore("Cipolla fondo", 0.72f, 0.55f, 0.68f));
                break;
            case "salsa_bianca":
                m.Add(Colore("Salsa bianca", 0.96f, 0.95f, 0.89f));
                m.Add(Colore("Tappo verde", 0.25f, 0.5f, 0.27f));
                m.Add(Colore("Etichetta verde", 0.3f, 0.55f, 0.3f));
                break;
            case "salsa_piccante":
                m.Add(Colore("Salsa piccante", 0.88f, 0.2f, 0.05f));
                m.Add(Colore("Tappo rosso", 0.7f, 0.09f, 0.04f));
                m.Add(Colore("Etichetta gialla", 0.98f, 0.8f, 0.2f));
                break;
        }
        return m.ToArray();
    }

    private static Material Colore(string nome, float r, float g, float b) => PreparaCucina.CreaMateriale(nome, new Color(r, g, b));

    /// <summary>Sulla piadina: ciuffi, fette e anelli al posto dei quadratini colorati.</summary>
    private static void AggiornaPezzi(Ingrediente i)
    {
        if (i == null || (i.materiali != null && i.materiali.Length > 0)) return;

        switch (i.codice)
        {
            case "insalata":
            case "pomodoro":
            case "cipolla":
                i.mesh = CreaForma("Pezzo " + i.codice, () => ModelloCibo.Pezzo(i.codice));
                i.materiali = Colori(i.codice, false);
                i.pezzi = i.codice == "pomodoro" ? 5 : i.codice == "insalata" ? 9 : 8;
                break;
            case "salsa_bianca":
            case "salsa_piccante":
                i.mesh = CreaForma("Salsa", ModelloCibo.Salsa);
                i.materiali = new[] { Colori(i.codice, false)[0] };
                i.pezzi = 1;
                break;
            default:
                return;
        }
        i.dimensionePezzo = Vector3.one;
        EditorUtility.SetDirty(i);
    }

    // ---------- Banco frigo ----------

    private static void CreaBancoFrigo()
    {
        Transform bancone = PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == "Bancone" || t.name == "Cube");
        if (bancone == null || bancone.Find(NomeFrigo) != null) return;

        // Il cubo resta come collider e come mobile spostabile, ma non si vede più
        MeshRenderer vecchio = bancone.GetComponent<MeshRenderer>();
        Undo.RecordObject(vecchio, "Nascondi bancone");
        vecchio.enabled = false;

        // Un contenitore con la scala inversa permette di lavorare in metri veri
        Transform frigo = new GameObject(NomeFrigo).transform;
        Undo.RegisterCreatedObjectUndo(frigo.gameObject, "Crea banco frigo");
        frigo.SetParent(bancone, false);
        Vector3 s = bancone.localScale;
        frigo.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        frigo.localPosition = new Vector3(0f, -0.5f, 0f);

        PreparaArredi.AggiungiPezzi(frigo, ModelloArredi.BancoFrigo(), false);
        foreach (Renderer r in frigo.GetComponentsInChildren<Renderer>())
        {
            if (r.sharedMaterial == PreparaIngresso.MaterialeVetro()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        Text insegna = PreparaIngresso.CreaScritta(frigo, new Vector3(0f, 0.47f, -0.508f), Quaternion.identity, new Vector2(2400f, 500f), 340, "KEBAB");
        insegna.color = new Color(1f, 0.93f, 0.75f);

        foreach (DistributoreIngrediente d in PreparaScena.Trova<DistributoreIngrediente>()) Incassa(d, frigo);
    }

    /// <summary>Sposta una postazione nel suo vano e ne rifà l'aspetto. Scorta e salvataggio restano i suoi.</summary>
    private static void Incassa(DistributoreIngrediente d, Transform frigo)
    {
        SerializedObject so = new SerializedObject(d);
        Ingrediente ingrediente = so.FindProperty("ingrediente").objectReferenceValue as Ingrediente;
        int posto = ingrediente != null ? Array.IndexOf(ModelloArredi.OrdineVaschette, ingrediente.codice) : -1;
        if (posto < 0) return;

        Transform t = d.transform;
        OggettoPiazzabile spostabile = d.GetComponent<OggettoPiazzabile>();
        if (spostabile != null) Undo.DestroyObjectImmediate(spostabile);
        foreach (Transform figlio in t.Cast<Transform>().ToArray()) Undo.DestroyObjectImmediate(figlio.gameObject);

        Undo.SetTransformParent(t, frigo, "Incassa vaschetta");
        Undo.RecordObject(t, "Incassa vaschetta");
        t.localPosition = new Vector3(ModelloArredi.CentroVaschette[posto], 1f, ModelloArredi.ZVaschette);
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;

        float largo = ModelloArredi.LarghezzaVaschette[posto];
        PreparaArredi.AggiungiPezzi(t, ModelloArredi.Vaschetta(largo), false);

        bool salsa = ingrediente.codice.StartsWith("salsa");
        GameObject[] livelli = salsa ? Bottiglie(t, ingrediente.codice) : Mucchi(t, ingrediente.codice, largo);
        PreparaNegozio.ImpostaElenco(d, "pezziVisibili", livelli);

        // Sporge appena dal piano, così il mirino la trova prima del bancone
        BoxCollider scatola = d.GetComponent<BoxCollider>();
        Undo.RecordObject(scatola, "Collider vaschetta");
        float alto = salsa ? 0.12f : 0.05f;
        scatola.size = new Vector3(largo - 0.02f, alto, ModelloArredi.ProfonditaVaschette);
        scatola.center = new Vector3(0f, alto / 2f, 0f);
    }

    /// <summary>Tre strati uno sull'altro: spariscono dall'alto man mano che la scorta cala.</summary>
    private static GameObject[] Mucchi(Transform padre, string codice, float largo)
    {
        float[] fondi = { -0.105f, -0.062f, -0.02f };
        GameObject[] livelli = new GameObject[fondi.Length];
        for (int i = 0; i < fondi.Length; i++)
        {
            int strato = i;
            Mesh mesh = CreaForma($"Mucchio {codice} {i + 1}",
                () => ModelloCibo.Mucchio(codice, largo - 0.03f, ModelloArredi.ProfonditaVaschette - 0.02f, fondi[strato], 0.035f, strato + 3));
            livelli[i] = ConMateriali(padre, mesh, Colori(codice, true), Vector3.zero);
        }
        return livelli;
    }

    private static GameObject[] Bottiglie(Transform padre, string codice)
    {
        Mesh mesh = CreaForma("Bottiglia", ModelloCibo.Bottiglia);
        GameObject[] bottiglie = new GameObject[3];
        for (int i = 0; i < bottiglie.Length; i++)
        {
            bottiglie[i] = ConMateriali(padre, mesh, Colori(codice, false), new Vector3((i - 1) * 0.095f, 0.004f - ModelloArredi.FondoVaschette, 0f));
        }
        return bottiglie;
    }

    private static GameObject ConMateriali(Transform padre, Mesh mesh, Material[] materiali, Vector3 posizione)
    {
        Transform t = PreparaCucina.AggiungiForma(padre, mesh, materiali[0], posizione, Vector3.one);
        t.GetComponent<MeshRenderer>().sharedMaterials = materiali;
        return t.gameObject;
    }

    // ---------- Interruttore del girarrosto ----------

    private static void AggiungiInterruttori(Catalogo catalogo)
    {
        // Quelli già nella scena
        foreach (Girarrosto g in PreparaScena.Trova<Girarrosto>())
        {
            Transform mobile = g.transform.parent;
            if (mobile == null || mobile.Find(NomeRiscaldatore) != null) continue;
            AggiungiRiscaldatore(mobile, g, 0f);
            Undo.RegisterCreatedObjectUndo(mobile.Find(NomeRiscaldatore).gameObject, "Aggiungi riscaldatore");
            Undo.RegisterCreatedObjectUndo(mobile.Find("Interruttore").gameObject, "Aggiungi interruttore");
        }

        // Quello in vendita
        Arredo arredo = catalogo.TrovaArredo("girarrosto");
        if (arredo == null || arredo.prefab == null || arredo.prefab.transform.Find(NomeRiscaldatore) != null) return;

        string percorso = AssetDatabase.GetAssetPath(arredo.prefab);
        GameObject modello = PrefabUtility.LoadPrefabContents(percorso);
        AggiungiRiscaldatore(modello.transform, modello.GetComponentInChildren<Girarrosto>(true), -0.05f);
        PrefabUtility.SaveAsPrefabAsset(modello, percorso);
        PrefabUtility.UnloadPrefabContents(modello);
    }

    private static void AggiungiRiscaldatore(Transform mobile, Girarrosto girarrosto, float spostamentoZ)
    {
        Transform riscaldatore = new GameObject(NomeRiscaldatore).transform;
        riscaldatore.SetParent(mobile, false);
        riscaldatore.localPosition = new Vector3(0f, 0f, spostamentoZ);
        List<Renderer> resistenze = PreparaArredi.AggiungiPezzi(riscaldatore, ModelloArredi.Riscaldatore(), false);

        Transform interruttore = new GameObject("Interruttore").transform;
        interruttore.SetParent(mobile, false);
        interruttore.localPosition = new Vector3(0.32f, 0.86f, -0.415f);
        List<Renderer> spia = PreparaArredi.AggiungiPezzi(interruttore, ModelloArredi.Interruttore(), false);
        interruttore.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.32f, 0.18f, 0.1f); // Un po' più grande: è facile da mirare
        PreparaCucina.Imposta(interruttore.gameObject.AddComponent<InterruttoreGirarrosto>(), "girarrosto", girarrosto);

        PreparaNegozio.ImpostaElenco(girarrosto, "resistenze", resistenze.ToArray());
        PreparaCucina.Imposta(girarrosto, "spia", spia[0]);
    }
}
