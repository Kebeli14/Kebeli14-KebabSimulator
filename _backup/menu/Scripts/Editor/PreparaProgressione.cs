using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Parte di "Prepara scena" che si occupa dell'ultima fase: reputazione, personale,
/// traguardi e sala sul retro.
/// </summary>
public static class PreparaProgressione
{
    private const string NomeSala = "Sala sul retro";

    // Passaggio nel muro di fondo, in metri lungo X
    private const float PassaggioDa = 2.4f;
    private const float PassaggioA = 4.4f;
    private const float AltezzaPassaggio = 2.4f;
    private const float ProfonditaSala = 4.9f;

    private static GameObject Partita => PreparaScena.Trova<GestoreGiornata>().First().gameObject;
    private static Transform Cerca(string nome) => PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == nome);

    // ---------- Componenti ----------

    public static void PreparaComponenti(Catalogo catalogo)
    {
        GameObject partita = Partita;
        if (partita.GetComponent<Reputazione>() == null) Undo.AddComponent<Reputazione>(partita);
        PreparaPersonale(partita);
        if (partita.GetComponent<GestoreTraguardi>() == null) Undo.AddComponent<GestoreTraguardi>(partita);

        // Mobili che si sbloccano con la reputazione
        Dictionary<string, float> stelle = new Dictionary<string, float> { { "girarrosto", 2.5f }, { "tavolo_ombrellone", 2f }, { "siepe", 1.8f }, { "frigorifero", 1.6f } };
        foreach (Arredo a in catalogo.arredi)
        {
            if (a == null || a.stelleMinime > 0f || !stelle.TryGetValue(a.codice, out float minime)) continue;
            a.stelleMinime = minime;
            EditorUtility.SetDirty(a);
        }
    }

    private static void PreparaPersonale(GameObject partita)
    {
        if (partita.GetComponent<GestorePersonale>() != null) return;
        Transform bancone = Cerca("Bancone") ?? Cerca("Cube");
        GestorePersonale g = Undo.AddComponent<GestorePersonale>(partita);

        SerializedObject so = new SerializedObject(g);
        SerializedProperty ruoli = so.FindProperty("ruoli");
        ruoli.arraySize = 3;
        Ruolo(ruoli.GetArrayElementAtIndex(0), "cassiere", "Cassiere", "Prende gli ordini e consegna i kebab pronti sul bancone", 1800,
            CreaPrefab<Cassiere>("Cassiere", new Color(0.72f, 0.14f, 0.12f)));
        Ruolo(ruoli.GetArrayElementAtIndex(1), "cuoco", "Cuoco", "Prepara gli ordini e lascia i kebab sul bancone", 3000,
            CreaPrefab<Cuoco>("Cuoco", new Color(0.95f, 0.95f, 0.93f)));
        Ruolo(ruoli.GetArrayElementAtIndex(2), "pulizie", "Addetto alle pulizie", "Sparecchia, butta i rifiuti e pulisce le macchie", 1500,
            CreaPrefab<AddettoPulizie>("Addetto pulizie", new Color(0.2f, 0.42f, 0.62f)));
        so.FindProperty("bancone").objectReferenceValue = bancone;
        so.FindProperty("ingresso").objectReferenceValue = Punto(partita.transform, "Ingresso personale", new Vector3(0f, 0f, -3.6f));
        so.FindProperty("riposo").objectReferenceValue = Punto(partita.transform, "Riposo personale", new Vector3(-4.2f, 0f, 3.2f));
        so.ApplyModifiedProperties();
    }

    private static void Ruolo(SerializedProperty p, string codice, string nome, string descrizione, int stipendio, Dipendente prefab)
    {
        p.FindPropertyRelative("codice").stringValue = codice;
        p.FindPropertyRelative("nome").stringValue = nome;
        p.FindPropertyRelative("descrizione").stringValue = descrizione;
        p.FindPropertyRelative("stipendio").intValue = stipendio;
        p.FindPropertyRelative("prefab").objectReferenceValue = prefab;
    }

    private static Transform Punto(Transform padre, string nome, Vector3 posizione)
    {
        Transform t = new GameObject(nome).transform;
        t.SetParent(padre, false);
        t.position = posizione;
        return t;
    }

    /// <summary>Stesso corpo dei clienti, con divisa e berretto.</summary>
    private static T CreaPrefab<T>(string nome, Color divisa) where T : Dipendente
    {
        string percorso = $"Assets/Prefab/{nome}.prefab";
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
        if (esistente != null) return esistente.GetComponent<T>();

        GameObject modello = new GameObject(nome);
        CapsuleCollider collider = modello.AddComponent<CapsuleCollider>();
        collider.height = 1.8f;
        collider.radius = 0.25f;
        collider.center = new Vector3(0f, 0.9f, 0f);

        NavMeshAgent agente = modello.AddComponent<NavMeshAgent>();
        agente.radius = 0.25f;
        agente.height = 1.8f;
        agente.speed = 2.1f;
        agente.angularSpeed = 480f;
        agente.acceleration = 9f;

        PreparaClienti.CreaCorpo(modello, $"Assets/Modelli/{nome}.asset");
        modello.AddComponent<T>();

        SerializedObject aspetto = new SerializedObject(modello.GetComponent<AspettoCliente>());
        aspetto.FindProperty("divisa").boolValue = true;
        aspetto.FindProperty("coloreDivisa").colorValue = divisa;
        aspetto.ApplyModifiedProperties();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, percorso);
        Object.DestroyImmediate(modello);
        return prefab.GetComponent<T>();
    }

    // ---------- Sala sul retro ----------

    public static void CreaSala()
    {
        if (PreparaScena.Trova<SalaRetro>().Any()) return;

        Transform muroFondo = Cerca("Muro_Fondo");
        Finitura crema = AssetDatabase.LoadAssetAtPath<Finitura>("Assets/Dati/Finiture/vernice_crema.asset");
        Finitura resina = AssetDatabase.LoadAssetAtPath<Finitura>("Assets/Dati/Finiture/resina.asset");
        if (muroFondo == null || !PreparaIngresso.Ingombro("Muro_Fondo", out Bounds fondo) || !PreparaIngresso.Ingombro("Muro_Sinistra", out Bounds sinistra)
            || !PreparaIngresso.Ingombro("Muro_Destra", out Bounds destra) || !PreparaIngresso.Ingombro("Soffitto", out Bounds soffitto))
        {
            Debug.LogError("Prepara scena: mancano i muri per creare la sala sul retro.");
            return;
        }

        GameObject radice = new GameObject(NomeSala);
        Undo.RegisterCreatedObjectUndo(radice, "Crea sala sul retro");
        GameObject dentro = new GameObject("Comprata");
        dentro.transform.SetParent(radice.transform, false);
        Transform d = dentro.transform;

        float x0 = sinistra.max.x, x1 = destra.min.x;           // Interno, uguale al locale
        float z0 = fondo.min.z, zMuro = fondo.max.z;            // Il muro che viene aperto
        float z1 = z0 + ProfonditaSala;                         // Fondo della sala
        float alto = soffitto.min.y, cima = soffitto.max.y;

        // Muro di fondo rifatto con il passaggio
        Muro(d, "Sala muro cucina", x0, 0f, z0, PassaggioDa, alto, zMuro, crema);
        Muro(d, "Sala muro angolo", PassaggioA, 0f, z0, x1, alto, zMuro, crema);
        Muro(d, "Sala muro sopra passaggio", PassaggioDa, AltezzaPassaggio, z0, PassaggioA, alto, zMuro, crema);

        // La stanza
        Muro(d, "Sala muro sinistro", sinistra.min.x, 0f, zMuro, x0, alto, z1, crema);
        Muro(d, "Sala muro destro", x1, 0f, zMuro, destra.max.x, alto, z1, crema);
        Muro(d, "Sala muro fondo", sinistra.min.x, 0f, z1, destra.max.x, alto, z1 + 0.22f, crema);
        Muro(d, "Sala soffitto", sinistra.min.x, alto, zMuro, destra.max.x, cima, z1 + 0.22f, crema);
        GameObject pavimento = Blocco(d, "Pavimento sala", x0, -0.032f, z0, x1, 0.008f, z1);
        PreparaRistrutturazione.Rinnovabile(pavimento.transform, TipoSuperficie.Pavimento, resina, resina);
        pavimento.AddComponent<AreaArredabile>();

        Light luce = new GameObject("Luce sala").AddComponent<Light>();
        luce.transform.SetParent(d, false);
        luce.transform.position = new Vector3((x0 + x1) / 2f, alto - 0.7f, (zMuro + z1) / 2f);
        luce.type = LightType.Point;
        luce.color = new Color(1f, 0.9f, 0.76f);
        luce.range = 9f;
        luce.intensity = 9f;
        luce.shadows = LightShadows.None;

        SalaRetro sala = radice.AddComponent<SalaRetro>();
        SerializedObject so = new SerializedObject(sala);
        so.FindProperty("bloccato").objectReferenceValue = muroFondo.gameObject;
        so.FindProperty("sbloccato").objectReferenceValue = dentro;
        so.FindProperty("prezzo").intValue = 80000;
        so.FindProperty("stelleMinime").floatValue = 3f;
        so.FindProperty("passaggio").boundsValue = new Bounds(
            new Vector3((PassaggioDa + PassaggioA) / 2f, AltezzaPassaggio / 2f, z0 - 0.4f),
            new Vector3(PassaggioA - PassaggioDa, AltezzaPassaggio - 0.1f, 0.75f));
        so.ApplyModifiedProperties();
        dentro.SetActive(false);
    }

    private static void Muro(Transform padre, string nome, float x0, float y0, float z0, float x1, float y1, float z1, Finitura finitura)
    {
        GameObject go = Blocco(padre, nome, x0, y0, z0, x1, y1, z1);
        PreparaRistrutturazione.Rinnovabile(go.transform, TipoSuperficie.Muro, finitura, finitura);
    }

    private static GameObject Blocco(Transform padre, string nome, float x0, float y0, float z0, float x1, float y1, float z1)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(padre, false);
        go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
        go.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
        go.AddComponent<MeshFilter>().sharedMesh = PreparaCucina.MeshBase(PrimitiveType.Cube);
        go.AddComponent<MeshRenderer>();
        go.AddComponent<BoxCollider>().size = Vector3.one;
        return go;
    }

    // ---------- Collegamenti ----------

    /// <summary>Riferimenti tra pezzi creati in momenti diversi.</summary>
    public static void Collega()
    {
        GameObject partita = Partita;
        Reputazione reputazione = partita.GetComponent<Reputazione>();
        GestoreTraguardi traguardi = partita.GetComponent<GestoreTraguardi>();

        foreach (Espansione e in PreparaScena.Trova<Espansione>())
        {
            PreparaCucina.Imposta(e, "portafoglio", partita.GetComponent<Portafoglio>());
            PreparaCucina.Imposta(e, "navigazione", partita.GetComponent<NavigazioneLocale>());
            PreparaCucina.Imposta(e, "reputazione", reputazione);
        }
        PreparaCucina.Imposta(traguardi, "giardino", PreparaScena.Trova<Giardino>().FirstOrDefault());
        PreparaCucina.Imposta(traguardi, "sala", PreparaScena.Trova<SalaRetro>().FirstOrDefault());

        foreach (InterfacciaGiornata i in PreparaScena.Trova<InterfacciaGiornata>())
        {
            PreparaCucina.Imposta(i, "reputazione", reputazione);
            PreparaCucina.Imposta(i, "traguardi", traguardi);
        }
        foreach (PortaLocale p in PreparaScena.Trova<PortaLocale>()) PreparaCucina.Imposta(p, "personale", partita.GetComponent<GestorePersonale>());
    }
}
