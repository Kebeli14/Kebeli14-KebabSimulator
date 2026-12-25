using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che permette ai clienti di sedersi: posti su sedie e panchine,
/// fascino degli arredi e cartaccia da sparecchiare.
/// </summary>
public static class PreparaTavoli
{
    private const string PercorsoCartaccia = "Assets/Prefab/Cartaccia.prefab";

    private static readonly Dictionary<string, int> fascino = new Dictionary<string, int>
    {
        { "bancone", 4 }, { "frigorifero", 3 }, { "cassa", 5 }, { "tavolo", 6 }, { "sedia", 3 },
        { "lampada_terra", 8 }, { "lampada_soffitto", 8 }, { "quadro", 10 }, { "pianta", 8 },
        { "panchina", 8 }, { "tavolo_ombrellone", 14 }, { "siepe", 8 }, { "girarrosto", 5 }
    };

    public static void Esegui(Catalogo catalogo)
    {
        foreach (Arredo a in catalogo.arredi)
        {
            if (a == null || a.fascino != 0 || !fascino.TryGetValue(a.codice, out int valore)) continue;
            a.fascino = valore;
            EditorUtility.SetDirty(a);
        }

        // Centro del sedile, nelle coordinate del mobile
        AggiungiPosti(catalogo.TrovaArredo("sedia"), true, new Vector3(0f, 0.47f, 0.05f));
        AggiungiPosti(catalogo.TrovaArredo("panchina"), false, new Vector3(-0.32f, 0.47f, 0.05f), new Vector3(0.32f, 0.47f, 0.05f));

        OggettoRaccoglibile cartaccia = CreaCartaccia();
        if (!catalogo.oggetti.Contains(cartaccia)) catalogo.oggetti.Add(cartaccia);
        EditorUtility.SetDirty(catalogo);

        PreparaCucina.Imposta(PreparaScena.Trova<GestoreClienti>().First(), "prefabCartaccia", cartaccia);
    }

    private static void AggiungiPosti(Arredo arredo, bool serveTavolo, params Vector3[] posizioni)
    {
        if (arredo == null || arredo.prefab == null || arredo.prefab.GetComponentInChildren<PostoASedere>(true) != null) return;

        string percorso = AssetDatabase.GetAssetPath(arredo.prefab);
        GameObject modello = PrefabUtility.LoadPrefabContents(percorso);

        foreach (Vector3 p in posizioni)
        {
            GameObject posto = new GameObject("Posto");
            posto.transform.SetParent(modello.transform, false);
            posto.transform.localPosition = p;
            posto.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Lo schienale è verso +Z

            SerializedObject so = new SerializedObject(posto.AddComponent<PostoASedere>());
            so.FindProperty("serveTavolo").boolValue = serveTavolo;
            so.ApplyModifiedProperties();
        }

        PrefabUtility.SaveAsPrefabAsset(modello, percorso);
        PrefabUtility.UnloadPrefabContents(modello);
    }

    private static OggettoRaccoglibile CreaCartaccia()
    {
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoCartaccia);
        if (esistente != null) return esistente.GetComponent<OggettoRaccoglibile>(); // Il flag rifiuto lo mette PreparaRistrutturazione

        GameObject modello = new GameObject("Cartaccia");
        modello.AddComponent<BoxCollider>().size = new Vector3(0.15f, 0.07f, 0.13f);

        Rigidbody rb = modello.AddComponent<Rigidbody>();
        rb.mass = 0.1f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        OggettoRaccoglibile oggetto = modello.AddComponent<OggettoRaccoglibile>();
        PreparaCucina.Imposta(oggetto, "tipo", "cartaccia");
        PreparaCucina.Imposta(oggetto, "nomeVisualizzato", "Cartaccia");

        // Tre palline schiacciate sembrano un foglio appallottolato
        Mesh sfera = PreparaCucina.MeshBase(PrimitiveType.Sphere);
        Material carta = PreparaCucina.CreaMateriale("Carta", new Color(0.93f, 0.92f, 0.88f));
        PreparaCucina.AggiungiForma(modello.transform, sfera, carta, new Vector3(0f, 0f, 0f), new Vector3(0.11f, 0.07f, 0.09f));
        PreparaCucina.AggiungiForma(modello.transform, sfera, carta, new Vector3(0.04f, -0.008f, 0.025f), new Vector3(0.07f, 0.05f, 0.075f));
        PreparaCucina.AggiungiForma(modello.transform, sfera, carta, new Vector3(-0.045f, -0.01f, -0.02f), new Vector3(0.06f, 0.045f, 0.07f));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, PercorsoCartaccia);
        Object.DestroyImmediate(modello);
        return prefab.GetComponent<OggettoRaccoglibile>();
    }
}
