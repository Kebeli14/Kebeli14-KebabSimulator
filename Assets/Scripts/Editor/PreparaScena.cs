using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu "Kebab Simulator > Prepara scena": aggiunge alla scena aperta i componenti
/// che servono agli script. Si può rilanciare quando si vuole (non crea doppioni)
/// e si annulla con Ctrl+Z.
/// </summary>
public static class PreparaScena
{
    private const string TagRaccoglibile = "Raccoglibile";
    /// <summary>Da aumentare ogni volta che il comando aggiunge qualcosa alla scena.</summary>
    public const int Versione = 14;

    private const string VoceMenu = "Kebab Simulator/Prepara scena";

    [MenuItem(VoceMenu, true)]
    private static bool Disponibile() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    [MenuItem(VoceMenu)]
    public static void Esegui()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Prepara scena");

        // Prima la cucina: crea o completa le piadine, che poi ricevono l'ID
        Catalogo catalogo = PreparaCucina.Esegui();
        int oggetti = PreparaRaccoglibili();
        PreparaSalvataggio(catalogo);
        PreparaGiocatore();
        bool interfaccia = PreparaInterfaccia();
        PreparaClienti.Esegui(catalogo);
        ModalitaArredo modalita = PreparaArredi.Esegui(catalogo);
        ModalitaPittura pittura = PreparaRistrutturazione.Esegui(catalogo);
        PreparaProgressione.PreparaComponenti(catalogo);
        PreparaPiatti.Esegui(catalogo);
        PreparaCitta.Esegui();
        PreparaProgressione.CreaSala();
        PreparaProgressione.CreaPortaGiardino();
        PreparaNegozio.Esegui(catalogo, modalita, pittura);
        PreparaArredi.RendiSpostabili();
        PreparaTavoli.Esegui(catalogo);
        PreparaFrigo.Esegui(catalogo);
        PreparaRistrutturazione.PreparaSporco(catalogo);
        PreparaProgressione.Collega();
        PreparaIndicatori.Esegui();
        PreparaMenu.Esegui();
        PreparaSuoni.Esegui(catalogo);
        AssetDatabase.SaveAssets();

        // Per ultima: se qualcosa si interrompe prima, il controllo se ne accorge
        SerializedObject salvataggio = new SerializedObject(Trova<GestoreSalvataggio>().First());
        salvataggio.FindProperty("versioneScena").intValue = Versione;
        salvataggio.ApplyModifiedProperties();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Scena pronta: {oggetti} oggetti raccoglibili, interfaccia {(interfaccia ? "collegata" : "NON collegata")}.");

        // Senza salvare, tutto questo andrebbe perso chiudendo Unity
        if (EditorSceneManager.SaveScene(SceneManager.GetActiveScene())) Debug.Log("Scena salvata.");
        else Debug.LogError("La scena NON è stata salvata: premi Ctrl+S.");
    }

    // ---------- Oggetti raccoglibili ----------

    private static int PreparaRaccoglibili()
    {
        HashSet<string> idUsati = new HashSet<string>();
        int quanti = 0;

        foreach (Transform t in Trova<Transform>())
        {
            GameObject go = t.gameObject;
            OggettoRaccoglibile oggetto = go.GetComponent<OggettoRaccoglibile>();
            if (oggetto == null && !go.CompareTag(TagRaccoglibile)) continue;

            // Aggiunge anche il Rigidbody, richiesto da OggettoRaccoglibile
            if (oggetto == null) oggetto = Undo.AddComponent<OggettoRaccoglibile>(go);

            SistemaCollider(go);

            // Gli oggetti sottili non devono attraversare il bancone cadendo
            Rigidbody rb = go.GetComponent<Rigidbody>();
            Undo.RecordObject(rb, "Prepara Rigidbody");
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            // Duplicando un oggetto con Ctrl+D si duplica anche l'ID: qui viene corretto
            SerializedObject so = new SerializedObject(oggetto);
            SerializedProperty id = so.FindProperty("id");
            if (string.IsNullOrEmpty(id.stringValue) || !idUsati.Add(id.stringValue))
            {
                id.stringValue = Guid.NewGuid().ToString("N");
                idUsati.Add(id.stringValue);
                so.ApplyModifiedProperties();
            }

            quanti++;
        }

        return quanti;
    }

    /// <summary>
    /// Una capsula schiacciata diventa quasi una sfera e fa rotolare l'oggetto:
    /// in quel caso la sostituisce con una scatola della misura della mesh.
    /// </summary>
    public static void SistemaCollider(GameObject go)
    {
        CapsuleCollider capsula = go.GetComponent<CapsuleCollider>();
        MeshFilter filtro = go.GetComponent<MeshFilter>();
        if (capsula == null || filtro == null || filtro.sharedMesh == null) return;

        Vector3 scala = go.transform.lossyScale;
        bool deformata = !Mathf.Approximately(scala.x, scala.y) || !Mathf.Approximately(scala.y, scala.z);
        if (!deformata) return;

        Undo.DestroyObjectImmediate(capsula);
        BoxCollider scatola = Undo.AddComponent<BoxCollider>(go);
        scatola.center = filtro.sharedMesh.bounds.center;
        scatola.size = filtro.sharedMesh.bounds.size;
    }

    // ---------- Salvataggio ----------

    private static void PreparaSalvataggio(Catalogo catalogo)
    {
        GestoreSalvataggio gestore = Trova<GestoreSalvataggio>().FirstOrDefault();
        if (gestore == null)
        {
            GameObject go = new GameObject("GestoreSalvataggio");
            Undo.RegisterCreatedObjectUndo(go, "Crea GestoreSalvataggio");
            gestore = Undo.AddComponent<GestoreSalvataggio>(go);
        }

        SerializedObject so = new SerializedObject(gestore);
        so.FindProperty("catalogo").objectReferenceValue = catalogo;
        so.ApplyModifiedProperties();
    }

    // ---------- Giocatore ----------

    /// <summary>Con il raggio predefinito (0,5) il giocatore non passa tra bancone e girarrosto.</summary>
    private static void PreparaGiocatore()
    {
        PlayerMovement giocatore = Trova<PlayerMovement>().FirstOrDefault();
        if (giocatore == null) return;

        CharacterController controller = giocatore.GetComponent<CharacterController>();
        if (!Mathf.Approximately(controller.radius, 0.5f)) return;

        Undo.RecordObject(controller, "Riduci raggio giocatore");
        controller.radius = 0.3f;
    }

    // ---------- Interfaccia ----------

    private static bool PreparaInterfaccia()
    {
        Interazione interazione = Trova<Interazione>().FirstOrDefault();
        Canvas canvas = Trova<Canvas>().FirstOrDefault(c => c.name == "Canvas");

        if (interazione == null || canvas == null)
        {
            Debug.LogError("Prepara scena: servono un oggetto con Interazione e un Canvas chiamato 'Canvas'.");
            return false;
        }

        InterfacciaGiocatore ui = canvas.GetComponent<InterfacciaGiocatore>();
        if (ui == null) ui = Undo.AddComponent<InterfacciaGiocatore>(canvas.gameObject);

        Transform mirino = canvas.transform.Find("Mirino");

        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("interazione").objectReferenceValue = interazione;
        so.FindProperty("mirino").objectReferenceValue = mirino != null ? mirino.GetComponent<Image>() : null;
        so.FindProperty("testoSuggerimento").objectReferenceValue = PreparaSuggerimento(canvas);
        so.FindProperty("testoNotifica").objectReferenceValue = TrovaOCreaTesto(canvas, "Notifica", 140f, 28);
        so.ApplyModifiedProperties();
        return true;
    }

    /// <summary>Suggerimento in alto a destra. Se lo sposti a mano, non viene più toccato.</summary>
    private static Text PreparaSuggerimento(Canvas canvas)
    {
        Text testo = TrovaOCreaTesto(canvas, "Suggerimento", 0f, 24);
        RectTransform rect = testo.rectTransform;
        testo.verticalOverflow = VerticalWrapMode.Overflow; // Le istruzioni della modalità arredo sono lunghe

        Vector2 centro = new Vector2(0.5f, 0.5f);
        if (rect.anchorMin != centro || rect.anchorMax != centro) return testo;

        Undo.RecordObject(rect, "Sposta suggerimento");
        Undo.RecordObject(testo, "Sposta suggerimento");
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-30f, -30f);
        rect.sizeDelta = new Vector2(560f, 120f);
        testo.alignment = TextAnchor.UpperRight;
        return testo;
    }

    private static Text TrovaOCreaTesto(Canvas canvas, string nome, float altezza, int dimensione)
    {
        Transform esistente = canvas.transform.Find(nome);
        if (esistente != null && esistente.TryGetComponent(out Text trovato)) return trovato;

        GameObject go = new GameObject(nome, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Crea " + nome);
        go.layer = canvas.gameObject.layer;
        go.transform.SetParent(canvas.transform, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, altezza);
        rect.sizeDelta = new Vector2(700f, 50f);

        Text testo = go.AddComponent<Text>();
        testo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        testo.fontSize = dimensione;
        testo.alignment = TextAnchor.MiddleCenter;
        testo.color = Color.white;
        testo.raycastTarget = false;

        // Ombra per leggere il testo anche sui muri chiari
        go.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
        return testo;
    }

    /// <summary>Tutti i componenti di un tipo nella scena aperta, anche su oggetti spenti.</summary>
    public static List<T> Trova<T>() where T : Component
    {
        return SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(radice => radice.GetComponentsInChildren<T>(true))
            .ToList();
    }
}
