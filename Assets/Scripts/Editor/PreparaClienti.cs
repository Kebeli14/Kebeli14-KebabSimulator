using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// Parte di "Prepara scena" che si occupa di clienti e giornata: prefab del cliente,
/// gestori, punti della strada, porta e interfaccia. Ciò che esiste già resta com'è.
/// </summary>
public static class PreparaClienti
{
    private const string PercorsoCliente = "Assets/Prefab/Cliente.prefab";
    private const string PercorsoForme = "Assets/Modelli/Cliente.asset";

    public static void Esegui(Catalogo catalogo)
    {
        Cliente prefab = CreaPrefabCliente();
        PreparaOstacoloGiocatore();

        GestoreGiornata giornata = PreparaScena.Trova<GestoreGiornata>().FirstOrDefault();
        if (giornata == null) giornata = CreaPartita(prefab, catalogo);

        // Rifacendo il prefab il collegamento può perdersi: qui viene sempre ripristinato
        PreparaCucina.Imposta(giornata.GetComponent<GestoreClienti>(), "prefabCliente", prefab);

        PreparaIngresso.Esegui(giornata);
        PreparaInterfaccia(giornata);
    }

    // ---------- Cliente ----------

    private static Cliente CreaPrefabCliente()
    {
        // Il prefab senza AspettoCliente è quello vecchio a capsula: va rifatto
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoCliente);
        if (esistente != null && esistente.GetComponent<AspettoCliente>() != null) return esistente.GetComponent<Cliente>();

        // L'origine è ai piedi, come serve al NavMeshAgent
        GameObject modello = new GameObject("Cliente");
        CapsuleCollider collider = modello.AddComponent<CapsuleCollider>();
        collider.height = 1.8f;
        collider.radius = 0.28f;
        collider.center = new Vector3(0f, 0.9f, 0f);

        NavMeshAgent agente = modello.AddComponent<NavMeshAgent>();
        agente.radius = 0.3f;
        agente.height = 1.8f;
        agente.speed = 1.7f;
        agente.angularSpeed = 300f;
        agente.acceleration = 6f;

        modello.AddComponent<Cliente>();
        CreaCorpo(modello);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, PercorsoCliente);
        Object.DestroyImmediate(modello);
        return prefab.GetComponent<Cliente>();
    }

    /// <summary>Costruisce scheletro e forme descritti in ModelloCliente.</summary>
    public static void CreaCorpo(GameObject modello, string percorsoForme = PercorsoForme)
    {
        Material opaco = PreparaCucina.CreaMateriale("Cliente", Color.white);
        AssetDatabase.DeleteAsset(percorsoForme);

        Dictionary<string, Transform> snodi = new Dictionary<string, Transform>();
        foreach (ModelloCliente.Snodo s in ModelloCliente.Snodi)
        {
            Transform t = new GameObject(s.nome).transform;
            t.SetParent(s.padre == null ? modello.transform : snodi[s.padre], false);
            t.localPosition = s.posizione;
            snodi.Add(s.nome, t);
        }

        SerializedObject aspetto = new SerializedObject(modello.AddComponent<AspettoCliente>());
        bool primaForma = true;

        foreach (ModelloCliente.Parte p in ModelloCliente.Parti())
        {
            Mesh mesh = CreaForma(p);
            if (primaForma) AssetDatabase.CreateAsset(mesh, percorsoForme);
            else AssetDatabase.AddObjectToAsset(mesh, percorsoForme);
            primaForma = false;

            Transform t = PreparaCucina.AggiungiForma(snodi[p.snodo], mesh, opaco, p.posizione, Vector3.one);
            t.name = p.nome;
            if (p.nome == "Berretto") snodi.Add(p.nome, t); // Visiera e nuca si accendono con lui

            // Ogni parte finisce nell'elenco del suo colore
            SerializedProperty elenco = aspetto.FindProperty(p.colore);
            elenco.arraySize++;
            elenco.GetArrayElementAtIndex(elenco.arraySize - 1).objectReferenceValue = t.GetComponent<Renderer>();

            switch (p.nome)
            {
                case "Corti": aspetto.FindProperty("capelliCorti").objectReferenceValue = t.gameObject; break;
                case "Lunghi": aspetto.FindProperty("capelliLunghi").objectReferenceValue = t.gameObject; break;
                case "Berretto": aspetto.FindProperty("berretto").objectReferenceValue = t.gameObject; break;
                case "Barba": aspetto.FindProperty("barba").objectReferenceValue = t.gameObject; break;
            }
        }
        aspetto.ApplyModifiedProperties();

        SerializedObject animazione = new SerializedObject(modello.AddComponent<AnimazioneCliente>());
        string[] campi = { "bacino", "busto", "testa", "spallaSx", "spallaDx", "gomitoSx", "gomitoDx", "ancaSx", "ancaDx", "ginocchioSx", "ginocchioDx" };
        for (int i = 0; i < campi.Length; i++)
        {
            string snodo = char.ToUpperInvariant(campi[i][0]) + campi[i].Substring(1);
            animazione.FindProperty(campi[i]).objectReferenceValue = snodi[snodo];
        }
        animazione.ApplyModifiedProperties();
    }

    private static Mesh CreaForma(ModelloCliente.Parte parte)
    {
        List<Vector3> vertici = new List<Vector3>();
        List<int> triangoli = new List<int>();
        ModelloCliente.CreaSuperficie(parte.anelli, vertici, triangoli);

        Mesh mesh = new Mesh { name = parte.nome };
        mesh.SetVertices(vertici);
        mesh.SetTriangles(triangoli, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Partita ----------

    /// <summary>I clienti girano attorno al giocatore invece di attraversarlo.</summary>
    private static void PreparaOstacoloGiocatore()
    {
        PlayerMovement giocatore = PreparaScena.Trova<PlayerMovement>().FirstOrDefault();
        if (giocatore == null || giocatore.GetComponent<NavMeshObstacle>() != null) return;

        NavMeshObstacle ostacolo = Undo.AddComponent<NavMeshObstacle>(giocatore.gameObject);
        ostacolo.shape = NavMeshObstacleShape.Capsule;
        ostacolo.center = new Vector3(0f, 1f, 0f);
        ostacolo.radius = 0.35f;
        ostacolo.height = 2f;
        ostacolo.carving = false;
    }

    private static GestoreGiornata CreaPartita(Cliente prefab, Catalogo catalogo)
    {
        GameObject partita = new GameObject("GestionePartita");
        Undo.RegisterCreatedObjectUndo(partita, "Crea GestionePartita");

        partita.AddComponent<NavigazioneLocale>();
        // Aggiunge anche GestoreClienti e Portafoglio, che gli servono
        GestoreGiornata giornata = partita.AddComponent<GestoreGiornata>();

        // La fila parte davanti al bancone e va verso l'ingresso (lato -Z)
        Bounds bancone = PreparaCucina.IngombroBancone();
        Transform puntoBancone = Punto(partita.transform, "Punto bancone", new Vector3(bancone.center.x, 0f, bancone.min.z - 0.75f));

        SerializedObject so = new SerializedObject(partita.GetComponent<GestoreClienti>());
        so.FindProperty("prefabCliente").objectReferenceValue = prefab;
        so.FindProperty("catalogo").objectReferenceValue = catalogo;
        so.FindProperty("puntoBancone").objectReferenceValue = puntoBancone;

        SerializedProperty strada = so.FindProperty("puntiStrada");
        strada.arraySize = 2;
        strada.GetArrayElementAtIndex(0).objectReferenceValue = Punto(partita.transform, "Strada sinistra", new Vector3(-9f, 0f, -10f));
        strada.GetArrayElementAtIndex(1).objectReferenceValue = Punto(partita.transform, "Strada destra", new Vector3(9f, 0f, -10f));
        so.ApplyModifiedProperties();
        return giornata;
    }

    private static Transform Punto(Transform padre, string nome, Vector3 posizione)
    {
        Transform punto = new GameObject(nome).transform;
        punto.SetParent(padre, false);
        punto.position = posizione;
        return punto;
    }

    // ---------- Interfaccia ----------

    private static void PreparaInterfaccia(GestoreGiornata giornata)
    {
        Canvas canvas = PreparaScena.Trova<Canvas>().FirstOrDefault(c => c.name == "Canvas");
        if (canvas == null || canvas.GetComponent<InterfacciaGiornata>() != null) return;

        Vector2 altoSinistra = new Vector2(0f, 1f);
        Text stato = Testo(canvas.transform, "Stato partita", altoSinistra, new Vector2(30f, -30f), new Vector2(560f, 100f), 24, TextAnchor.UpperLeft);
        Text ordine = Testo(canvas.transform, "Ordine", altoSinistra, new Vector2(30f, -140f), new Vector2(400f, 300f), 24, TextAnchor.UpperLeft);

        GameObject pannello = new GameObject("Riepilogo", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(pannello, "Crea riepilogo");
        Vector2 centro = new Vector2(0.5f, 0.5f);
        Posiziona(pannello, canvas.transform, centro, Vector2.zero, new Vector2(520f, 380f));
        Image sfondo = pannello.AddComponent<Image>();
        sfondo.color = new Color(0f, 0f, 0f, 0.85f);
        sfondo.raycastTarget = false;
        Text riepilogo = Testo(pannello.transform, "Testo", centro, Vector2.zero, new Vector2(480f, 340f), 26, TextAnchor.MiddleCenter);
        pannello.SetActive(false);

        InterfacciaGiornata ui = Undo.AddComponent<InterfacciaGiornata>(canvas.gameObject);
        PreparaCucina.Imposta(ui, "giornata", giornata);
        PreparaCucina.Imposta(ui, "clienti", giornata.GetComponent<GestoreClienti>());
        PreparaCucina.Imposta(ui, "portafoglio", giornata.GetComponent<Portafoglio>());
        PreparaCucina.Imposta(ui, "testoStato", stato);
        PreparaCucina.Imposta(ui, "testoOrdine", ordine);
        PreparaCucina.Imposta(ui, "pannelloRiepilogo", pannello);
        PreparaCucina.Imposta(ui, "testoRiepilogo", riepilogo);
    }

    public static Text Testo(Transform padre, string nome, Vector2 ancora, Vector2 posizione, Vector2 misura, int dimensione, TextAnchor allineamento)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Crea " + nome);
        Posiziona(go, padre, ancora, posizione, misura);

        Text testo = go.AddComponent<Text>();
        testo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        testo.fontSize = dimensione;
        testo.alignment = allineamento;
        testo.color = Color.white;
        testo.raycastTarget = false;
        testo.verticalOverflow = VerticalWrapMode.Overflow;
        go.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
        return testo;
    }

    public static void Posiziona(GameObject go, Transform padre, Vector2 ancora, Vector2 posizione, Vector2 misura)
    {
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = ancora;
        rect.anchoredPosition = posizione;
        rect.sizeDelta = misura;
    }
}
