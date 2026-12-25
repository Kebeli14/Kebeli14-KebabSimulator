using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Parte di "Prepara scena" per ciò che si legge a colpo d'occhio: soldi in alto a destra e pazienza dei clienti.</summary>
public static class PreparaIndicatori
{
    private const string PercorsoCliente = "Assets/Prefab/Cliente.prefab";

    public static void Esegui()
    {
        PreparaPazienza();
        PreparaSoldi();
    }

    private static void PreparaPazienza()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoCliente);
        if (prefab == null || prefab.GetComponent<IndicatorePazienza>() != null) return;

        // Colore pieno, uguale di giorno e di sera
        const string percorso = "Assets/Materiali/Pazienza.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(percorso);
        if (m == null)
        {
            PreparaCucina.CreaCartella("Assets/Materiali");
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Cull", 0f); // Visibile da entrambi i lati
            AssetDatabase.CreateAsset(m, percorso);
        }

        GameObject modello = PrefabUtility.LoadPrefabContents(PercorsoCliente);
        PreparaCucina.Imposta(modello.AddComponent<IndicatorePazienza>(), "materiale", m);
        PrefabUtility.SaveAsPrefabAsset(modello, PercorsoCliente);
        PrefabUtility.UnloadPrefabContents(modello);
    }

    private static void PreparaSoldi()
    {
        Canvas canvas = PreparaScena.Trova<Canvas>().FirstOrDefault(c => c.name == "Canvas");
        if (canvas == null || canvas.GetComponentInChildren<InterfacciaSoldi>(true) != null) return;

        GameObject pannello = new GameObject("Soldi", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(pannello, "Crea soldi");
        PreparaClienti.Posiziona(pannello, canvas.transform, Vector2.one, new Vector2(-24f, -20f), new Vector2(210f, 48f));
        pannello.transform.SetAsFirstSibling(); // Dietro al computer, quando è aperto
        Image sfondo = pannello.AddComponent<Image>();
        sfondo.color = new Color(0.07f, 0.09f, 0.11f, 0.7f);
        sfondo.raycastTarget = false;

        Vector2 centro = new Vector2(0.5f, 0.5f);
        GameObject moneta = new GameObject("Moneta", typeof(RectTransform));
        PreparaClienti.Posiziona(moneta, pannello.transform, centro, new Vector2(-80f, 0f), new Vector2(36f, 36f));
        RawImage immagine = moneta.AddComponent<RawImage>();
        immagine.texture = PreparaNegozio.CaricaIcona("moneta");
        immagine.raycastTarget = false;

        Text testo = PreparaClienti.Testo(pannello.transform, "Cifra", new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(150f, 48f), 26, TextAnchor.MiddleRight);
        testo.fontStyle = FontStyle.Bold;
        testo.horizontalOverflow = HorizontalWrapMode.Overflow;

        InterfacciaSoldi soldi = pannello.AddComponent<InterfacciaSoldi>();
        PreparaCucina.Imposta(soldi, "portafoglio", PreparaScena.Trova<Portafoglio>().First());
        PreparaCucina.Imposta(soldi, "testo", testo);
        PreparaCucina.Imposta(soldi, "moneta", moneta.GetComponent<RectTransform>());

        // I suggerimenti restano in alto a destra, subito sotto
        Transform suggerimento = canvas.transform.Find("Suggerimento");
        if (suggerimento == null) return;
        RectTransform rect = suggerimento.GetComponent<RectTransform>();
        if (rect.anchorMin != Vector2.one || rect.anchoredPosition.y < -60f) return; // Spostato a mano
        Undo.RecordObject(rect, "Sposta suggerimento");
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -82f);
    }
}
