using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Parte di "Prepara scena" che si occupa dell'arredamento: crea i mobili in vendita
/// da ModelloArredi, la modalità arredo e rende spostabili gli oggetti già nel locale.
/// </summary>
public static class PreparaArredi
{
    private const string CartellaArredi = "Assets/Dati/Arredi";
    private const string CartellaPrefab = "Assets/Prefab/Arredi";

    public static ModalitaArredo Esegui(Catalogo catalogo)
    {
        PreparaCucina.CreaCartella(CartellaArredi);
        PreparaCucina.CreaCartella(CartellaPrefab);

        foreach (ModelloArredi.Scheda s in ModelloArredi.Schede()) Aggiungi(catalogo, CreaArredo(s, null));
        Aggiungi(catalogo, CreaGirarrosto(catalogo));
        EditorUtility.SetDirty(catalogo);

        return PreparaModalita();
    }

    private static void Aggiungi(Catalogo catalogo, Arredo arredo)
    {
        if (!catalogo.arredi.Contains(arredo)) catalogo.arredi.Add(arredo);
    }

    // ---------- Mobili in vendita ----------

    /// <summary>completa permette di aggiungere script al modello prima che diventi un prefab.</summary>
    private static Arredo CreaArredo(ModelloArredi.Scheda s, Action<GameObject> completa)
    {
        string percorso = $"{CartellaArredi}/{s.codice}.asset";
        Arredo arredo = AssetDatabase.LoadAssetAtPath<Arredo>(percorso);
        if (arredo == null)
        {
            arredo = ScriptableObject.CreateInstance<Arredo>();
            arredo.codice = s.codice;
            arredo.nome = s.nome;
            arredo.prezzo = s.prezzo;
            arredo.colori = s.colori;
            AssetDatabase.CreateAsset(arredo, percorso);
        }
        if (arredo.icona == null)
        {
            arredo.icona = PreparaNegozio.CaricaIcona("arredo_" + s.codice);
            EditorUtility.SetDirty(arredo);
        }
        if (arredo.prefab != null) return arredo;

        GameObject modello = new GameObject(s.nome);
        List<Renderer> colorabili = AggiungiPezzi(modello.transform, s, true);

        if (s.luce != 0f) AggiungiLuce(modello.transform, s.luce);

        OggettoPiazzabile piazzabile = modello.AddComponent<OggettoPiazzabile>();
        Configura(piazzabile, arredo, s.nome, s.superficie, s.piano, "");
        PreparaNegozio.ImpostaElenco(piazzabile, "colorabili", colorabili.ToArray());
        completa?.Invoke(modello);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, $"{CartellaPrefab}/{s.codice}.prefab");
        UnityEngine.Object.DestroyImmediate(modello);
        arredo.prefab = prefab.GetComponent<OggettoPiazzabile>();
        EditorUtility.SetDirty(arredo);
        return arredo;
    }

    /// <summary>Costruisce le forme di una scheda sotto "padre". Restituisce i pezzi che cambiano colore.</summary>
    public static List<Renderer> AggiungiPezzi(Transform padre, ModelloArredi.Scheda s, bool conCollider)
    {
        List<Renderer> colorabili = new List<Renderer>();
        foreach (ModelloArredi.Pezzo p in s.pezzi)
        {
            // Il cilindro di Unity è alto 2: la misura va dimezzata in altezza
            PrimitiveType tipo = p.forma == ModelloArredi.Forma.Cubo ? PrimitiveType.Cube
                : p.forma == ModelloArredi.Forma.Cilindro ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
            Vector3 scala = p.misura;
            if (tipo == PrimitiveType.Cylinder) scala.y /= 2f;

            bool tinta = p.materiale == "tinta";
            Material materiale = tinta ? PreparaCucina.CreaMateriale("Arredo", Color.white)
                : p.materiale == "Vetro" ? PreparaIngresso.MaterialeVetro()
                : PreparaCucina.CreaMateriale(p.materiale, ModelloArredi.ColoreMateriale(p.materiale));
            Mesh mesh = PreparaCucina.MeshBase(tipo);
            Transform t = PreparaCucina.AggiungiForma(padre, mesh, materiale, p.posizione, scala);
            t.localRotation = Quaternion.Euler(p.rotazione.x, p.rotazione.y, p.rotazione.z);

            if (tinta) colorabili.Add(t.GetComponent<Renderer>());
            if (conCollider && p.solido)
            {
                BoxCollider scatola = t.gameObject.AddComponent<BoxCollider>();
                scatola.center = mesh.bounds.center;
                scatola.size = mesh.bounds.size;
            }
        }
        return colorabili;
    }

    private static void AggiungiLuce(Transform padre, float altezza)
    {
        GameObject go = new GameObject("Luce");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(0f, altezza, 0f);
        Light luce = go.AddComponent<Light>();
        luce.type = LightType.Point;
        luce.color = new Color(1f, 0.86f, 0.65f);
        luce.range = 6f;
        luce.intensity = 4f;
        luce.shadows = LightShadows.None; // Tante lampade con ombre peserebbero troppo
    }

    /// <summary>Girarrosto completo e funzionante, venduto senza carne.</summary>
    private static Arredo CreaGirarrosto(Catalogo catalogo)
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda { codice = "girarrosto", nome = "Girarrosto", prezzo = 45000,
                colori = new[] { new Color(0.62f, 0.64f, 0.66f), new Color(0.72f, 0.14f, 0.12f), new Color(0.15f, 0.15f, 0.17f) } }
            .Cubo("tinta", 0f, 0.5f, 0f, 1f, 1f, 0.8f)
            .Cubo("Telaio", 0f, 1.6f, 0.34f, 0.7f, 1.2f, 0.06f)
            .Cilindro("Metallo", 0f, 1.5f, 0f, 0.05f, 1.2f, 0.05f, false);

        return CreaArredo(s, modello =>
        {
            Mesh forma = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Modelli/Carne_Kebab.asset");
            Transform carne = PreparaCucina.AggiungiForma(modello.transform, forma, PreparaCucina.CreaMateriale("Carne", new Color(0.45f, 0.21f, 0.09f)),
                new Vector3(0f, 1.52f, 0f), new Vector3(0.42f, 0.46f, 0.42f));
            carne.name = "Carne";
            CapsuleCollider collider = carne.gameObject.AddComponent<CapsuleCollider>();
            collider.radius = 0.5f;
            collider.height = 2f;

            Girarrosto g = carne.gameObject.AddComponent<Girarrosto>();
            PreparaCucina.Imposta(g, "carne", catalogo.TrovaIngrediente("carne"));
            PreparaCucina.Imposta(g, "prodotto", catalogo.TrovaProdotto("carne"));
            PreparaNegozio.ImpostaElenco(g, "partiRotanti", new UnityEngine.Object[] { carne });

            SerializedObject so = new SerializedObject(g);
            so.FindProperty("vuotoAllInizio").boolValue = true;
            so.ApplyModifiedProperties();
        });
    }

    private static void Configura(OggettoPiazzabile p, Arredo arredo, string nome, SuperficieArredo superficie, bool piano, string id)
    {
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("arredo").objectReferenceValue = arredo;
        so.FindProperty("nome").stringValue = nome;
        so.FindProperty("superficie").intValue = (int)superficie;
        so.FindProperty("piano").boolValue = piano;
        so.FindProperty("id").stringValue = id;
        so.ApplyModifiedProperties();
    }

    // ---------- Modalità arredo ----------

    private static ModalitaArredo PreparaModalita()
    {
        GameObject partita = PreparaScena.Trova<GestoreGiornata>().First().gameObject;
        ModalitaArredo modalita = partita.GetComponent<ModalitaArredo>();
        if (modalita != null) return modalita;

        modalita = Undo.AddComponent<ModalitaArredo>(partita);
        PreparaCucina.Imposta(modalita, "interazione", PreparaScena.Trova<Interazione>().First());
        PreparaCucina.Imposta(modalita, "portafoglio", partita.GetComponent<Portafoglio>());
        PreparaCucina.Imposta(modalita, "giornata", partita.GetComponent<GestoreGiornata>());
        PreparaCucina.Imposta(modalita, "clienti", partita.GetComponent<GestoreClienti>());
        PreparaCucina.Imposta(modalita, "navigazione", partita.GetComponent<NavigazioneLocale>());
        PreparaCucina.Imposta(modalita, "materialeValido",
            PreparaIngresso.RendiTrasparente(PreparaCucina.CreaMateriale("Anteprima verde", new Color(0.2f, 0.9f, 0.3f, 0.45f))));
        PreparaCucina.Imposta(modalita, "materialeVietato",
            PreparaIngresso.RendiTrasparente(PreparaCucina.CreaMateriale("Anteprima rossa", new Color(0.95f, 0.15f, 0.1f, 0.45f))));
        return modalita;
    }

    // ---------- Oggetti già nel locale ----------

    public static void RendiSpostabili()
    {
        Transform bancone = Cerca("Bancone") ?? Cerca("Cube");
        if (bancone != null)
        {
            Spostabile(bancone, "Bancone principale", SuperficieArredo.Pavimento, true);

            // La fila deve seguire il bancone quando viene spostato
            Transform punto = Cerca("Punto bancone");
            if (punto != null && punto.parent != bancone) Undo.SetTransformParent(punto, bancone, "Collega la fila al bancone");
        }

        RaggruppaGirarrosto();
        Spostabile(Cerca("Computer"), "Computer", SuperficieArredo.Pavimento, false);
        Spostabile(Cerca("Cestino"), "Cestino", SuperficieArredo.Pavimento, false);

        foreach (Postazione p in PreparaScena.Trova<Postazione>())
        {
            // Le vaschette dentro il banco frigo si muovono con lui
            if (p.GetComponentInParent<OggettoPiazzabile>(true) == null) Spostabile(p.transform, p.name, SuperficieArredo.Piano, false);
        }
    }

    private static Transform Cerca(string nome) => PreparaScena.Trova<Transform>().FirstOrDefault(t => t.name == nome);

    /// <summary>Mobile, spiedo e carne erano oggetti separati: qui diventano un pezzo unico.</summary>
    private static void RaggruppaGirarrosto()
    {
        Transform mobile = Cerca("Mobile_Girarrosto");
        if (mobile == null || mobile.GetComponentInParent<OggettoPiazzabile>() != null) return;

        GameObject gruppo = new GameObject("Girarrosto principale");
        Undo.RegisterCreatedObjectUndo(gruppo, "Raggruppa girarrosto");
        gruppo.transform.position = new Vector3(mobile.position.x, 0f, mobile.position.z);

        foreach (string nome in new[] { "Mobile_Girarrosto", "Spiedo", "Carne_Kebab" })
        {
            Transform t = Cerca(nome);
            if (t != null) Undo.SetTransformParent(t, gruppo.transform, "Raggruppa girarrosto");
        }
        Spostabile(gruppo.transform, "Girarrosto principale", SuperficieArredo.Pavimento, false);
    }

    private static void Spostabile(Transform t, string nome, SuperficieArredo superficie, bool piano)
    {
        if (t == null || t.GetComponent<OggettoPiazzabile>() != null) return;
        Configura(Undo.AddComponent<OggettoPiazzabile>(t.gameObject), null, nome, superficie, piano, Guid.NewGuid().ToString("N"));
    }
}
