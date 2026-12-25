using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che si occupa del menu: piatti, merce, frigo bibite, congelatore
/// e i due forni. Ciò che esiste già resta com'è.
/// </summary>
public static class PreparaPiatti
{
    private const string Cartella = "Assets/Dati/Piatti";

    public static void Esegui(Catalogo catalogo)
    {
        PreparaCucina.CreaCartella(Cartella);

        Prodotto bibite = Merce(catalogo, "bibite", "Bibite", "lattine", 1200, 24, new Color(0.78f, 0.12f, 0.12f));
        Prodotto pizze = Merce(catalogo, "pizze", "Pizze", "pezzi", 2000, 10, new Color(0.95f, 0.75f, 0.35f));
        Prodotto patatine = Merce(catalogo, "patatine", "Patatine", "porzioni", 1600, 20, new Color(1f, 0.84f, 0.3f));
        Prodotto legna = Merce(catalogo, "legna", "Legna", "ceppi", 800, 20, new Color(0.45f, 0.3f, 0.18f));

        CreaPiatto(catalogo, "kebab", "Kebab", 450, true, 0.7f, null, "", 0f);
        Piatto pizza = CreaPiatto(catalogo, "pizza", "Pizza", 750, true, 0.4f, pizze, "Congelatore", 28f);
        Piatto fritte = CreaPiatto(catalogo, "patatine", "Patatine", 300, false, 0.4f, patatine, "Congelatore", 20f);
        Piatto bibita = CreaPiatto(catalogo, "bibita", "Bibita", 200, false, 0.5f, bibite, "Frigo bibite", 0f);

        Pietanza(catalogo, bibita, "Bibita", ModelloPiatti.Bibita(), new Vector3(0.033f, 0.06f, 0.033f), 0.33f, 0.35f, Color.white, Color.white);
        Pietanza(catalogo, pizza, "Pizza", ModelloPiatti.Pizza(), new Vector3(0.16f, 0.013f, 0.16f), 0.47f, 0.5f, new Color(0.96f, 0.91f, 0.78f), new Color(0.87f, 0.6f, 0.27f));
        Pietanza(catalogo, fritte, "Patatine", ModelloPiatti.Patatine(), new Vector3(0.05f, 0.07f, 0.035f), 0.35f, 0.3f, new Color(0.97f, 0.94f, 0.76f), new Color(0.96f, 0.72f, 0.2f));

        Vendi(catalogo, PreparaArredi.CreaArredo(ModelloPiatti.FrigoBibite(), m => Frigo(m, bibita)), 0f);
        Vendi(catalogo, PreparaArredi.CreaArredo(ModelloPiatti.Congelatore(), m => Congelatore(m, pizza, fritte)), 0f);
        Vendi(catalogo, PreparaArredi.CreaArredo(ModelloPiatti.FornoElettrico(), Elettrico), 1.5f);
        Vendi(catalogo, PreparaArredi.CreaArredo(ModelloPiatti.FornoLegna(), m => Legna(m, legna)), 3f);
        EditorUtility.SetDirty(catalogo);

        PreparaTaglio(catalogo);

        GameObject partita = PreparaScena.Trova<GestoreGiornata>().First().gameObject;
        Listino listino = partita.GetComponent<Listino>();
        if (listino == null) listino = Undo.AddComponent<Listino>(partita);
        PreparaCucina.Imposta(listino, "catalogo", catalogo);
    }

    // ---------- Taglio della carne ----------

    /// <summary>Piatto di metallo sul bancone e affettatrice, che compare davanti allo spiedo.</summary>
    private static void PreparaTaglio(Catalogo catalogo)
    {
        const string percorsoLama = "Assets/Prefab/Affettatrice.prefab";
        GameObject lama = AssetDatabase.LoadAssetAtPath<GameObject>(percorsoLama);
        if (lama == null)
        {
            GameObject modello = new GameObject("Affettatrice");
            PreparaArredi.AggiungiPezzi(modello.transform, ModelloPiatti.Affettatrice(), false);
            lama = PrefabUtility.SaveAsPrefabAsset(modello, percorsoLama);
            Object.DestroyImmediate(modello);
        }

        Ingrediente carne = catalogo.TrovaIngrediente("carne");
        OggettoRaccoglibile piatto = PreparaRistrutturazione.CreaOggetto("Piatto di metallo", "piatto_carne", new Vector3(0f, 0.004f, 0f), new Vector3(0.37f, 0.036f, 0.206f), 0.6f,
            ModelloPiatti.PiattoMetallo(), modello =>
            {
                PiattoCarne p = modello.AddComponent<PiattoCarne>();
                PreparaCucina.Imposta(p, "carne", carne);
                PreparaCucina.Imposta(p, "affettatrice", lama.transform);
            });
        if (!catalogo.oggetti.Contains(piatto)) catalogo.oggetti.Add(piatto);

        // Sul bancone dal lato cucina, vicino alla carta
        Bounds banco = PreparaCucina.IngombroBancone();
        PreparaRistrutturazione.MettiInScena(piatto, new Vector3(banco.center.x + 0.75f, banco.max.y + 0.03f, banco.center.z + 0.39f));

        GameObject occhi = PreparaScena.Trova<Interazione>().First().gameObject;
        if (occhi.GetComponent<TaglioCarne>() == null) Undo.AddComponent<TaglioCarne>(occhi);
    }

    // ---------- Schede ----------

    private static Prodotto Merce(Catalogo catalogo, string codice, string nome, string unita, int prezzo, int quantita, Color colore)
    {
        Prodotto p = PreparaNegozio.CreaProdotto(codice, nome, unita, prezzo, quantita, colore);
        if (!catalogo.prodotti.Contains(p)) catalogo.prodotti.Add(p);
        if (p.icona != null) return p;
        p.icona = PreparaNegozio.CaricaIcona("prodotto_" + codice);
        EditorUtility.SetDirty(p);
        return p;
    }

    private static Piatto CreaPiatto(Catalogo catalogo, string codice, string nome, int prezzo, bool principale, float richiesta, Prodotto prodotto, string mobile, float cottura)
    {
        string percorso = $"{Cartella}/{codice}.asset";
        Piatto p = AssetDatabase.LoadAssetAtPath<Piatto>(percorso);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<Piatto>();
            p.codice = codice;
            p.nome = nome;
            p.prezzoConsigliato = prezzo;
            p.principale = principale;
            p.richiesta = richiesta;
            p.prodotto = prodotto;
            p.mobile = mobile;
            p.secondiCottura = cottura;
            AssetDatabase.CreateAsset(p, percorso);
        }
        if (!catalogo.piatti.Contains(p)) catalogo.piatti.Add(p);
        return p;
    }

    private static void Vendi(Catalogo catalogo, Arredo arredo, float stelle)
    {
        if (catalogo.arredi.Contains(arredo)) return;
        arredo.stelleMinime = stelle;
        EditorUtility.SetDirty(arredo);
        catalogo.arredi.Add(arredo);
    }

    // ---------- Pietanze ----------

    private static void Pietanza(Catalogo catalogo, Piatto piatto, string nome, ModelloArredi.Scheda forme, Vector3 mezza, float distanza, float massa, Color cruda, Color cotta)
    {
        if (piatto.prefab == null)
        {
            piatto.prefab = PreparaRistrutturazione.CreaOggetto(nome, piatto.codice, Vector3.zero, mezza * 2f, massa, forme, modello =>
            {
                Pietanza p = modello.AddComponent<Pietanza>();
                PreparaCucina.Imposta(p, "piatto", piatto);
                PreparaNegozio.ImpostaElenco(p, "daColorare", modello.GetComponentsInChildren<Renderer>()
                    .Where(r => r.sharedMaterial != null && r.sharedMaterial.name == "Arredo").ToArray());

                SerializedObject so = new SerializedObject(p);
                so.FindProperty("mezzaMisura").vector3Value = mezza;
                so.FindProperty("distanzaMano").floatValue = distanza;
                so.FindProperty("cruda").colorValue = cruda;
                so.FindProperty("cotta").colorValue = cotta;
                so.ApplyModifiedProperties();
            });
            EditorUtility.SetDirty(piatto);
        }
        if (!catalogo.oggetti.Contains(piatto.prefab)) catalogo.oggetti.Add(piatto.prefab);
    }

    // ---------- Mobili ----------

    private static GameObject Gruppo(Transform padre, string nome, ModelloArredi.Scheda forme)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(padre, false);
        PreparaArredi.AggiungiPezzi(go.transform, forme, false);
        return go;
    }

    private static void Scomparto(GameObject dove, Piatto piatto, GameObject[] livelli)
    {
        DistributorePietanza d = dove.AddComponent<DistributorePietanza>();
        PreparaCucina.Imposta(d, "piatto", piatto);
        PreparaCucina.Imposta(d, "prodotto", piatto.prodotto);
        PreparaNegozio.ImpostaElenco(d, "pezziVisibili", livelli);
        SerializedObject so = new SerializedObject(d);
        so.FindProperty("capacita").intValue = piatto.prodotto.quantitaPerScatola * 2;
        so.FindProperty("quantitaIniziale").intValue = 0;
        so.ApplyModifiedProperties();
    }

    private static void Frigo(GameObject modello, Piatto bibita)
    {
        GameObject[] ripiani = new GameObject[4];
        for (int i = 0; i < 4; i++) ripiani[i] = Gruppo(modello.transform, "Ripiano", ModelloPiatti.RipianoBibite(i));
        Scomparto(modello, bibita, ripiani);
    }

    private static void Congelatore(GameObject modello, Piatto pizza, Piatto patatine)
    {
        foreach (Piatto p in new[] { pizza, patatine })
        {
            bool sinistra = p == pizza;
            GameObject lato = new GameObject(sinistra ? "Pizze" : "Patatine");
            lato.transform.SetParent(modello.transform, false);

            // Avvolge metà mobile: il mirino trova lo scomparto da qualunque lato
            BoxCollider zona = lato.AddComponent<BoxCollider>();
            zona.center = new Vector3(sinistra ? -0.33f : 0.33f, 0.45f, 0f);
            zona.size = new Vector3(0.66f, 0.9f, 0.73f);

            GameObject[] livelli = new GameObject[3];
            for (int i = 0; i < 3; i++) livelli[i] = Gruppo(lato.transform, "Livello", sinistra ? ModelloPiatti.LivelloPizze(i) : ModelloPiatti.LivelloPatatine(i));
            Scomparto(lato, p, livelli);
        }
    }

    private static Forno AggiungiForno(GameObject modello, Vector3[] posti, float velocita)
    {
        Forno f = modello.AddComponent<Forno>();
        Transform[] punti = new Transform[posti.Length];
        for (int i = 0; i < posti.Length; i++)
        {
            punti[i] = new GameObject("Posto").transform;
            punti[i].SetParent(modello.transform, false);
            punti[i].localPosition = posti[i];
        }
        PreparaNegozio.ImpostaElenco(f, "posti", punti);
        SerializedObject so = new SerializedObject(f);
        so.FindProperty("velocita").floatValue = velocita;
        so.ApplyModifiedProperties();
        return f;
    }

    private static void Elettrico(GameObject modello) => AggiungiForno(modello, ModelloPiatti.PostiElettrico, 1f);

    private static void Legna(GameObject modello, Prodotto legna)
    {
        Forno f = AggiungiForno(modello, ModelloPiatti.PostiLegna, 1.6f);
        PreparaCucina.Imposta(f, "legna", legna);

        GameObject[] file = new GameObject[4];
        for (int i = 0; i < 4; i++) file[i] = Gruppo(modello.transform, "Ceppi", ModelloPiatti.FilaCeppi(i));
        PreparaNegozio.ImpostaElenco(f, "ceppiVisibili", file);

        GameObject fuoco = Gruppo(modello.transform, "Fuoco", ModelloPiatti.Fuoco());
        Light luce = new GameObject("Bagliore").AddComponent<Light>();
        luce.transform.SetParent(fuoco.transform, false);
        luce.transform.localPosition = new Vector3(0.1f, 1.12f, 0f);
        luce.type = LightType.Point;
        luce.color = new Color(1f, 0.55f, 0.2f);
        luce.range = 2.5f;
        luce.intensity = 2.5f;
        luce.shadows = LightShadows.None;
        PreparaCucina.Imposta(f, "fuoco", fuoco);
        PreparaCucina.Imposta(f, "bagliore", luce);
    }
}
