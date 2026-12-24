using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che si occupa della ristrutturazione: finiture, superfici da
/// rinnovare, attrezzi per pulire, rifiuti del Giorno 0 e cassonetto.
/// </summary>
public static class PreparaRistrutturazione
{
    private const string CartellaFiniture = "Assets/Dati/Finiture";
    private const string CartellaTexture = "Assets/Texture";
    private const string NomePavimento = "Pavimento locale";

    // ---------- Finiture e superfici ----------

    public static ModalitaPittura Esegui(Catalogo catalogo)
    {
        PreparaCucina.CreaCartella(CartellaFiniture);

        Finitura muroVecchio = Crea(catalogo, "muro_vecchio", "Muro rovinato", TipoSuperficie.Muro, "muro_vecchio", Color.white, 3f, 0, 0.1f, true);
        Finitura pavimentoVecchio = Crea(catalogo, "pavimento_vecchio", "Pavimento rovinato", TipoSuperficie.Pavimento, "pav_vecchio", Color.white, 1.6f, 0, 0.15f, true);

        Crea(catalogo, "vernice_bianca", "Vernice bianca", TipoSuperficie.Muro, "muro_intonaco", new Color(0.95f, 0.95f, 0.93f), 3f, 60, 0.15f);
        Finitura crema = Crea(catalogo, "vernice_crema", "Vernice crema", TipoSuperficie.Muro, "muro_intonaco", new Color(0.95f, 0.88f, 0.73f), 3f, 60, 0.15f);
        Crea(catalogo, "vernice_salvia", "Vernice salvia", TipoSuperficie.Muro, "muro_intonaco", new Color(0.66f, 0.74f, 0.6f), 3f, 60, 0.15f);
        Crea(catalogo, "vernice_azzurra", "Vernice azzurra", TipoSuperficie.Muro, "muro_intonaco", new Color(0.62f, 0.76f, 0.84f), 3f, 60, 0.15f);
        Crea(catalogo, "vernice_senape", "Vernice senape", TipoSuperficie.Muro, "muro_intonaco", new Color(0.88f, 0.68f, 0.3f), 3f, 60, 0.15f);
        Crea(catalogo, "vernice_mattone", "Vernice mattone", TipoSuperficie.Muro, "muro_intonaco", new Color(0.74f, 0.36f, 0.26f), 3f, 60, 0.15f);
        Crea(catalogo, "piastrelle_metro", "Piastrelle bianche", TipoSuperficie.Muro, "muro_metro", Color.white, 0.8f, 120, 0.75f);
        Crea(catalogo, "mattoni", "Mattoni a vista", TipoSuperficie.Muro, "muro_mattoni", Color.white, 1f, 100, 0.1f);

        Finitura resina = Crea(catalogo, "resina", "Resina grigia", TipoSuperficie.Pavimento, "pav_resina", Color.white, 3f, 40, 0.55f);
        Crea(catalogo, "piastrelle", "Piastrelle grigie", TipoSuperficie.Pavimento, "pav_piastrelle", Color.white, 1f, 60, 0.5f);
        Crea(catalogo, "cotto", "Cotto", TipoSuperficie.Pavimento, "pav_cotto", Color.white, 1.2f, 70, 0.25f);
        Crea(catalogo, "scacchi", "Scacchi", TipoSuperficie.Pavimento, "pav_scacchi", Color.white, 0.8f, 80, 0.65f);
        Crea(catalogo, "parquet_chiaro", "Parquet chiaro", TipoSuperficie.Pavimento, "pav_parquet_chiaro", Color.white, 1f, 90, 0.4f);
        Crea(catalogo, "parquet_scuro", "Parquet scuro", TipoSuperficie.Pavimento, "pav_parquet_scuro", Color.white, 1f, 90, 0.4f);
        EditorUtility.SetDirty(catalogo);

        CreaPavimento();
        foreach (Transform t in PreparaScena.Trova<Transform>())
        {
            switch (t.name)
            {
                case "Muro_Sinistra":
                case "Muro_Destra":
                case "Muro_Fondo":
                case "Soffitto":
                case "Muro sopra":
                case "Muro sotto":
                case "Muro_Fronte_Sx":
                case "Muro_Fronte_Dx":
                case "Muro_Sopra_Porta":
                    Rinnovabile(t, TipoSuperficie.Muro, muroVecchio, crema);
                    break;
                case NomePavimento:
                    Rinnovabile(t, TipoSuperficie.Pavimento, pavimentoVecchio, resina);
                    break;
            }
        }

        return CreaModalita();
    }

    private static Finitura Crea(Catalogo catalogo, string codice, string nome, TipoSuperficie tipo, string texture, Color colore,
        float metri, int prezzo, float lucido, bool rovinata = false)
    {
        string percorso = $"{CartellaFiniture}/{codice}.asset";
        Finitura f = AssetDatabase.LoadAssetAtPath<Finitura>(percorso);
        if (f == null)
        {
            f = ScriptableObject.CreateInstance<Finitura>();
            f.codice = codice;
            f.nome = nome;
            f.tipo = tipo;
            f.metriPerRipetizione = metri;
            f.prezzoAlMetro = prezzo;
            f.rovinata = rovinata;
            f.materiale = PreparaCucina.CreaMateriale("Finitura " + codice, colore);
            f.materiale.SetTexture("_BaseMap", CaricaTexture(texture));
            f.materiale.SetFloat("_Smoothness", lucido);
            EditorUtility.SetDirty(f.materiale);
            if (!rovinata) f.icona = PreparaNegozio.CaricaIcona("finitura_" + codice);
            AssetDatabase.CreateAsset(f, percorso);
        }
        if (!catalogo.finiture.Contains(f)) catalogo.finiture.Add(f);
        return f;
    }

    private static Texture2D CaricaTexture(string nome)
    {
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CartellaTexture}/{nome}.png");
        if (t == null) Debug.LogWarning($"Prepara scena: manca la texture {CartellaTexture}/{nome}.png");
        return t;
    }

    private static void Rinnovabile(Transform t, TipoSuperficie tipo, Finitura vecchia, Finitura normale)
    {
        MeshRenderer disegno = t.GetComponent<MeshRenderer>();
        if (disegno == null || t.GetComponent<SuperficieRinnovabile>() != null) return;
        if (disegno.sharedMaterial == null) disegno.sharedMaterial = normale.materiale; // Senza, nell'editor sarebbe rosa

        SerializedObject so = new SerializedObject(Undo.AddComponent<SuperficieRinnovabile>(t.gameObject));
        so.FindProperty("tipo").intValue = (int)tipo;
        so.FindProperty("id").stringValue = Guid.NewGuid().ToString("N");
        so.FindProperty("finituraVecchia").objectReferenceValue = vecchia;
        so.FindProperty("finituraNormale").objectReferenceValue = normale;
        so.ApplyModifiedProperties();
    }

    /// <summary>Lastra sottile dentro il locale: il piano grande della scena resta com'è, fa da strada.</summary>
    private static void CreaPavimento()
    {
        if (PreparaScena.Trova<Transform>().Any(t => t.name == NomePavimento) || !TrovaInterno(out Bounds interno)) return;

        const float spessore = 0.04f;
        const float sporge = 0.008f; // Appena sopra lo zero, così i mobili già piazzati non affondano
        GameObject lastra = new GameObject(NomePavimento);
        Undo.RegisterCreatedObjectUndo(lastra, "Crea pavimento");
        lastra.transform.position = new Vector3(interno.center.x, sporge - spessore / 2f, interno.center.z);
        lastra.transform.localScale = new Vector3(interno.size.x, spessore, interno.size.z);
        lastra.AddComponent<MeshFilter>().sharedMesh = PreparaCucina.MeshBase(PrimitiveType.Cube);
        lastra.AddComponent<MeshRenderer>();
        lastra.AddComponent<BoxCollider>().size = Vector3.one;
    }

    private static bool TrovaInterno(out Bounds interno)
    {
        interno = default;
        if (!PreparaIngresso.Ingombro("Muro_Sinistra", out Bounds sinistra) || !PreparaIngresso.Ingombro("Muro_Destra", out Bounds destra)
            || !PreparaIngresso.Ingombro("Muro_Fondo", out Bounds fondo) || !PreparaIngresso.Ingombro("Soffitto", out Bounds soffitto))
        {
            Debug.LogError("Prepara scena: mancano i muri per calcolare l'interno del locale.");
            return false;
        }

        Vector3 min = new Vector3(sinistra.max.x, 0f, sinistra.min.z);
        Vector3 max = new Vector3(destra.min.x, soffitto.min.y, fondo.min.z);
        interno = new Bounds((min + max) * 0.5f, max - min);
        return true;
    }

    private static ModalitaPittura CreaModalita()
    {
        GameObject partita = PreparaScena.Trova<GestoreGiornata>().First().gameObject;
        ModalitaPittura m = partita.GetComponent<ModalitaPittura>();
        if (m != null) return m;

        m = Undo.AddComponent<ModalitaPittura>(partita);
        PreparaCucina.Imposta(m, "interazione", PreparaScena.Trova<Interazione>().First());
        PreparaCucina.Imposta(m, "portafoglio", partita.GetComponent<Portafoglio>());
        PreparaCucina.Imposta(m, "giornata", partita.GetComponent<GestoreGiornata>());
        PreparaCucina.Imposta(m, "clienti", partita.GetComponent<GestoreClienti>());
        return m;
    }

    // ---------- Sporco e attrezzi ----------

    public static void PreparaSporco(Catalogo catalogo)
    {
        OggettoRaccoglibile cartaccia = catalogo.oggetti.First(o => o != null && o.Tipo == "cartaccia");
        OggettoRaccoglibile scatola = catalogo.oggetti.First(o => o != null && o.Tipo == "scatola");
        SegnaRifiuto(cartaccia);
        OggettoRaccoglibile sacco = CreaSacco();
        OggettoRaccoglibile mocio = CreaMocio();
        OggettoRaccoglibile spugna = CreaSpugna();
        foreach (OggettoRaccoglibile o in new[] { sacco, mocio, spugna })
        {
            if (!catalogo.oggetti.Contains(o)) catalogo.oggetti.Add(o);
        }
        EditorUtility.SetDirty(catalogo);

        if (!TrovaInterno(out Bounds interno)) return;
        MettiInScena(mocio, new Vector3(interno.min.x + 0.45f, 1.02f, interno.min.z + 1.2f));
        MettiInScena(spugna, new Vector3(interno.min.x + 0.45f, 0.1f, interno.min.z + 1.8f));
        CreaCassonetto(interno);
        PreparaGestore(interno, new[] { scatola, sacco, cartaccia, scatola, cartaccia });

        // Chi parte dal Giorno 0 ha qualcosa in più, per pagare i lavori
        SerializedObject soldi = new SerializedObject(PreparaScena.Trova<Portafoglio>().First());
        if (soldi.FindProperty("centesimiIniziali").intValue == 5000)
        {
            soldi.FindProperty("centesimiIniziali").intValue = 25000;
            soldi.ApplyModifiedProperties();
        }
    }

    private static void PreparaGestore(Bounds interno, OggettoRaccoglibile[] rifiuti)
    {
        if (PreparaScena.Trova<GestoreSporco>().Any()) return;

        GameObject partita = PreparaScena.Trova<GestoreGiornata>().First().gameObject;
        GameObject go = new GameObject("GestoreSporco");
        go.SetActive(false); // Si accende quando i collegamenti sono pronti
        Undo.RegisterCreatedObjectUndo(go, "Crea GestoreSporco");
        GestoreSporco gestore = go.AddComponent<GestoreSporco>();

        Material[] macchie = new Material[4];
        for (int i = 0; i < macchie.Length; i++)
        {
            macchie[i] = PreparaIngresso.RendiTrasparente(PreparaCucina.CreaMateriale("Macchia " + (i + 1), Color.white));
            macchie[i].SetTexture("_BaseMap", CaricaTexture("macchia_" + (i + 1)));
            macchie[i].SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(macchie[i]);
        }

        PreparaCucina.Imposta(gestore, "giornata", partita.GetComponent<GestoreGiornata>());
        PreparaCucina.Imposta(gestore, "clienti", partita.GetComponent<GestoreClienti>());
        PreparaCucina.Imposta(gestore, "forma", PreparaCucina.MeshBase(PrimitiveType.Quad));
        PreparaNegozio.ImpostaElenco(gestore, "varianti", macchie);
        PreparaNegozio.ImpostaElenco(gestore, "rifiuti", rifiuti);

        // Un margine dai muri, e sotto il soffitto
        SerializedObject so = new SerializedObject(gestore);
        so.FindProperty("interno").boundsValue = new Bounds(interno.center, interno.size - new Vector3(1.4f, 0.6f, 1.6f));
        so.ApplyModifiedProperties();
        go.SetActive(true);
    }

    private static void SegnaRifiuto(OggettoRaccoglibile prefab)
    {
        SerializedObject so = new SerializedObject(prefab);
        if (so.FindProperty("rifiuto").boolValue) return;
        so.FindProperty("rifiuto").boolValue = true;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(prefab);
    }

    /// <summary>Mette nella scena una copia dell'attrezzo, con un ID suo per il salvataggio.</summary>
    private static void MettiInScena(OggettoRaccoglibile prefab, Vector3 posizione)
    {
        if (PreparaScena.Trova<OggettoRaccoglibile>().Any(o => o.Tipo == prefab.Tipo)) return;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
        Undo.RegisterCreatedObjectUndo(go, "Crea " + prefab.name);
        go.transform.position = posizione;
        PreparaCucina.Imposta(go.GetComponent<OggettoRaccoglibile>(), "id", Guid.NewGuid().ToString("N"));
    }

    private static OggettoRaccoglibile CreaOggetto(string nome, string tipo, Vector3 centroCollider, Vector3 misuraCollider, float massa,
        ModelloArredi.Scheda forme, Action<GameObject> completa)
    {
        string percorso = $"Assets/Prefab/{nome}.prefab";
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
        if (esistente != null) return esistente.GetComponent<OggettoRaccoglibile>();

        GameObject modello = new GameObject(nome);
        BoxCollider scatola = modello.AddComponent<BoxCollider>();
        scatola.center = centroCollider;
        scatola.size = misuraCollider;
        Rigidbody rb = modello.AddComponent<Rigidbody>();
        rb.mass = massa;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        OggettoRaccoglibile oggetto = modello.AddComponent<OggettoRaccoglibile>();
        PreparaCucina.Imposta(oggetto, "tipo", tipo);
        PreparaCucina.Imposta(oggetto, "nomeVisualizzato", nome);
        PreparaArredi.AggiungiPezzi(modello.transform, forme, false);
        completa(modello);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, percorso);
        UnityEngine.Object.DestroyImmediate(modello);
        return prefab.GetComponent<OggettoRaccoglibile>();
    }

    private static OggettoRaccoglibile CreaSacco()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Sfera("Sacco", 0f, -0.02f, 0f, 0.44f, 0.42f, 0.42f)
            .Sfera("Sacco", 0.06f, -0.1f, 0.04f, 0.4f, 0.26f, 0.4f)
            .Sfera("Sacco", -0.07f, -0.08f, -0.05f, 0.34f, 0.3f, 0.36f)
            .Cilindro("Sacco", 0f, 0.2f, 0f, 0.07f, 0.09f, 0.07f)
            .Sfera("Sacco", 0f, 0.26f, 0f, 0.15f, 0.07f, 0.12f)
            .Cilindro("Rosso", 0f, 0.19f, 0f, 0.085f, 0.02f, 0.085f);
        OggettoRaccoglibile sacco = CreaOggetto("Sacco", "sacco", new Vector3(0f, -0.02f, 0f), new Vector3(0.4f, 0.42f, 0.38f), 2f, s, _ => { });
        SegnaRifiuto(sacco);
        return sacco;
    }

    /// <summary>L'origine è a metà manico: in mano la testa arriva a terra.</summary>
    private static OggettoRaccoglibile CreaMocio()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cilindro("Legno", 0f, -0.2f, 0f, 0.03f, 1.35f, 0.03f)
            .Cilindro("Blu", 0f, 0.44f, 0f, 0.036f, 0.12f, 0.036f)
            .Cilindro("Blu", 0f, -0.86f, 0f, 0.1f, 0.05f, 0.1f);
        // Frange aperte a ventaglio
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI * 2f * i / 10f;
            s.Cilindro("Frange", Mathf.Cos(a) * 0.07f, -0.93f, Mathf.Sin(a) * 0.07f, 0.05f, 0.15f, 0.05f, false, -Mathf.Sin(a) * 35f, Mathf.Cos(a) * 35f);
        }

        return CreaOggetto("Mocio", "mocio", new Vector3(0f, -0.26f, 0f), new Vector3(0.26f, 1.5f, 0.26f), 1.5f, s, modello =>
        {
            // Resta in piedi da solo invece di cadere
            modello.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            ImpostaAttrezzo(modello, TipoAttrezzo.Mocio);
        });
    }

    private static OggettoRaccoglibile CreaSpugna()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cubo("Spugna", 0f, 0.008f, 0f, 0.16f, 0.045f, 0.1f)
            .Cubo("Abrasivo", 0f, -0.022f, 0f, 0.16f, 0.016f, 0.1f);
        return CreaOggetto("Spugna", "spugna", Vector3.zero, new Vector3(0.16f, 0.06f, 0.1f), 0.2f, s, modello => ImpostaAttrezzo(modello, TipoAttrezzo.Spugna));
    }

    private static void ImpostaAttrezzo(GameObject modello, TipoAttrezzo tipo)
    {
        SerializedObject so = new SerializedObject(modello.AddComponent<AttrezzoPulizia>());
        so.FindProperty("tipo").intValue = (int)tipo;
        so.ApplyModifiedProperties();
    }

    /// <summary>Fuori, a sinistra della porta: più vicino del cestino quando ci sono tanti rifiuti.</summary>
    private static void CreaCassonetto(Bounds interno)
    {
        if (PreparaScena.Trova<Transform>().Any(t => t.name == "Cassonetto")) return;

        GameObject go = new GameObject("Cassonetto");
        Undo.RegisterCreatedObjectUndo(go, "Crea cassonetto");
        go.transform.position = new Vector3(interno.center.x - 3.4f, 0f, interno.min.z - 0.75f);

        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cubo("Cassonetto", 0f, 0.6f, 0f, 1.3f, 0.95f, 0.8f)
            .Cubo("Cassonetto", 0f, 1.09f, 0f, 1.38f, 0.05f, 0.88f)
            .Cubo("Telaio", 0f, 1.14f, 0.06f, 1.34f, 0.06f, 0.74f, true, -5f)
            .Cubo("Telaio", 0f, 1.12f, -0.42f, 0.5f, 0.03f, 0.05f)
            .Cubo("Cassonetto", 0f, 0.62f, -0.41f, 1.1f, 0.06f, 0.03f)
            .Cubo("Cassonetto", 0f, 0.4f, -0.41f, 1.1f, 0.06f, 0.03f);
        foreach (float x in new[] { -0.52f, 0.52f })
        {
            foreach (float z in new[] { -0.28f, 0.28f }) s.Cilindro("Telaio", x, 0.08f, z, 0.16f, 0.06f, 0.16f, false, 0f, 90f);
        }
        PreparaArredi.AggiungiPezzi(go.transform, s, false);

        BoxCollider scatola = go.AddComponent<BoxCollider>();
        scatola.center = new Vector3(0f, 0.59f, 0f);
        scatola.size = new Vector3(1.38f, 1.18f, 0.88f);
        go.AddComponent<Cestino>();
    }
}
