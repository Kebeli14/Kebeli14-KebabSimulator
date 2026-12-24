using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// Parte di "Prepara scena" che si occupa di clienti e giornata: prefab del cliente,
/// gestori, punti della strada, cartello e interfaccia. Ciò che esiste già resta com'è.
/// </summary>
public static class PreparaClienti
{
    private const string PercorsoCliente = "Assets/Prefab/Cliente.prefab";

    public static void Esegui(Catalogo catalogo)
    {
        Cliente prefab = CreaPrefabCliente();
        PreparaOstacoloGiocatore();

        GestoreGiornata giornata = PreparaScena.Trova<GestoreGiornata>().FirstOrDefault();
        if (giornata == null) giornata = CreaPartita(prefab, catalogo);

        if (!PreparaScena.Trova<CartelloApertura>().Any()) CreaCartello(giornata);
        PreparaInterfaccia(giornata);
    }

    // ---------- Cliente ----------

    private static Cliente CreaPrefabCliente()
    {
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoCliente);
        if (esistente != null) return esistente.GetComponent<Cliente>();

        // L'origine è ai piedi, come serve al NavMeshAgent
        GameObject modello = new GameObject("Cliente");
        CapsuleCollider collider = modello.AddComponent<CapsuleCollider>();
        collider.height = 1.8f;
        collider.radius = 0.3f;
        collider.center = new Vector3(0f, 0.9f, 0f);

        NavMeshAgent agente = modello.AddComponent<NavMeshAgent>();
        agente.radius = 0.3f;
        agente.height = 1.8f;
        agente.speed = 2.2f;
        agente.angularSpeed = 360f;
        agente.acceleration = 10f;

        Material vestiti = PreparaCucina.CreaMateriale("Cliente", Color.white);
        Material pelle = PreparaCucina.CreaMateriale("Pelle", new Color(0.87f, 0.67f, 0.53f));
        Material scuro = PreparaCucina.CreaMateriale("Occhi", new Color(0.1f, 0.08f, 0.08f));

        Transform corpo = Forma(modello.transform, PrimitiveType.Capsule, vestiti, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 0.7f, 0.38f));
        Forma(modello.transform, PrimitiveType.Sphere, pelle, new Vector3(0f, 1.58f, 0f), new Vector3(0.32f, 0.38f, 0.34f));
        Forma(modello.transform, PrimitiveType.Sphere, scuro, new Vector3(-0.07f, 1.62f, 0.15f), Vector3.one * 0.045f);
        Forma(modello.transform, PrimitiveType.Sphere, scuro, new Vector3(0.07f, 1.62f, 0.15f), Vector3.one * 0.045f);

        PreparaCucina.Imposta(modello.AddComponent<Cliente>(), "corpo", corpo.GetComponent<Renderer>());

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, PercorsoCliente);
        Object.DestroyImmediate(modello);
        return prefab.GetComponent<Cliente>();
    }

    private static Transform Forma(Transform padre, PrimitiveType tipo, Material materiale, Vector3 posizione, Vector3 scala)
    {
        return PreparaCucina.AggiungiForma(padre, PreparaCucina.MeshBase(tipo), materiale, posizione, scala);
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

    /// <summary>Cartello sul muro sinistro, all'altezza degli occhi.</summary>
    private static void CreaCartello(GestoreGiornata giornata)
    {
        Vector3 posizione = new Vector3(-4.82f, 1.6f, 2f);
        Transform muro = PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == "Muro_Sinistra");
        if (muro != null && muro.TryGetComponent(out Renderer r)) posizione.x = r.bounds.max.x + 0.03f;

        GameObject cartello = new GameObject("Cartello apertura");
        Undo.RegisterCreatedObjectUndo(cartello, "Crea cartello");
        cartello.transform.position = posizione;
        cartello.AddComponent<BoxCollider>().size = new Vector3(0.06f, 0.5f, 0.8f);

        Material cornice = PreparaCucina.CreaMateriale("Cestino", new Color(0.2f, 0.22f, 0.24f));
        Material pannello = PreparaCucina.CreaMateriale("Cartello", Color.white);
        Forma(cartello.transform, PrimitiveType.Cube, cornice, Vector3.zero, new Vector3(0.04f, 0.5f, 0.8f));
        Transform colorato = Forma(cartello.transform, PrimitiveType.Cube, pannello, new Vector3(0.015f, 0f, 0f), new Vector3(0.04f, 0.42f, 0.72f));

        CartelloApertura componente = cartello.AddComponent<CartelloApertura>();
        PreparaCucina.Imposta(componente, "giornata", giornata);
        PreparaCucina.Imposta(componente, "pannello", colorato.GetComponent<Renderer>());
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

    private static Text Testo(Transform padre, string nome, Vector2 ancora, Vector2 posizione, Vector2 misura, int dimensione, TextAnchor allineamento)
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

    private static void Posiziona(GameObject go, Transform padre, Vector2 ancora, Vector2 posizione, Vector2 misura)
    {
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = ancora;
        rect.anchoredPosition = posizione;
        rect.sizeDelta = misura;
    }
}
