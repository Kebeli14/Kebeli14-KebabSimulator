using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Parte di "Prepara scena" che si occupa della merce: prodotti, scatole, scorte delle
/// postazioni, computer, zona consegne e schermata del negozio. Ciò che esiste già resta com'è.
/// </summary>
public static class PreparaNegozio
{
    private const string CartellaProdotti = "Assets/Dati/Prodotti";
    private const string PercorsoScatola = "Assets/Prefab/Scatola.prefab";

    private static readonly Vector2 MisuraPannello = new Vector2(1040f, 660f);
    private static readonly Color testoSpento = new Color(0.75f, 0.78f, 0.8f);
    private static readonly Color fondoCarta = new Color(1f, 1f, 1f, 0.06f);
    private static readonly Color fondoImmagine = new Color(0.47f, 0.56f, 0.62f); // Chiaro quanto basta per i mobili neri
    private static readonly Color verde = new Color(0.16f, 0.55f, 0.25f);

    public static void Esegui(Catalogo catalogo, ModalitaArredo modalita, ModalitaPittura pittura)
    {
        CreaProdotti(catalogo);
        Scatola scatola = CreaPrefabScatola();
        OggettoRaccoglibile oggetto = scatola.GetComponent<OggettoRaccoglibile>();
        if (!catalogo.oggetti.Contains(oggetto)) catalogo.oggetti.Add(oggetto);
        EditorUtility.SetDirty(catalogo);

        CollegaScorte(catalogo);

        GestoreGiornata partita = PreparaScena.Trova<GestoreGiornata>().First();
        GestoreConsegne consegne = PreparaConsegne(partita.gameObject, scatola);
        InterfacciaNegozio negozio = PreparaSchermata(catalogo, consegne, modalita, pittura);
        if (negozio != null) PreparaComputer(negozio);

    }

    // ---------- Prodotti ----------

    private static void CreaProdotti(Catalogo catalogo)
    {
        PreparaCucina.CreaCartella(CartellaProdotti);
        Prodotto[] prodotti =
        {
            CreaProdotto("carne", "Carne", "porzioni", 3500, 30, new Color(0.6f, 0.2f, 0.12f)),
            CreaProdotto("piadine", "Piadine", "pezzi", 600, 20, new Color(0.9f, 0.76f, 0.52f)),
            CreaProdotto("carta", "Carta", "fogli", 300, 40, new Color(0.93f, 0.92f, 0.88f)),
            CreaProdotto("insalata", "Insalata", "porzioni", 500, 20, new Color(0.35f, 0.65f, 0.2f)),
            CreaProdotto("pomodoro", "Pomodoro", "porzioni", 600, 20, new Color(0.85f, 0.16f, 0.1f)),
            CreaProdotto("cipolla", "Cipolla", "porzioni", 400, 20, new Color(0.72f, 0.5f, 0.75f)),
            CreaProdotto("salsa_bianca", "Salsa bianca", "porzioni", 500, 25, new Color(0.96f, 0.95f, 0.88f)),
            CreaProdotto("salsa_piccante", "Salsa piccante", "porzioni", 500, 25, new Color(0.95f, 0.4f, 0.05f))
        };

        foreach (Prodotto p in prodotti)
        {
            if (!catalogo.prodotti.Contains(p)) catalogo.prodotti.Add(p);
            if (p.icona != null) continue;
            p.icona = CaricaIcona("prodotto_" + p.codice);
            EditorUtility.SetDirty(p);
        }
    }

    public static Texture2D CaricaIcona(string nome)
    {
        Texture2D icona = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Icone/{nome}.png");
        if (icona == null) Debug.LogWarning($"Prepara scena: manca l'immagine Assets/Icone/{nome}.png");
        return icona;
    }

    public static Prodotto CreaProdotto(string codice, string nome, string unita, int prezzo, int quantita, Color colore)
    {
        string percorso = $"{CartellaProdotti}/{codice}.asset";
        Prodotto prodotto = AssetDatabase.LoadAssetAtPath<Prodotto>(percorso);
        if (prodotto != null) return prodotto;

        prodotto = ScriptableObject.CreateInstance<Prodotto>();
        prodotto.codice = codice;
        prodotto.nome = nome;
        prodotto.unita = unita;
        prodotto.prezzo = prezzo;
        prodotto.quantitaPerScatola = quantita;
        prodotto.colore = colore;
        AssetDatabase.CreateAsset(prodotto, percorso);
        return prodotto;
    }

    // ---------- Scatola ----------

    private static Scatola CreaPrefabScatola()
    {
        GameObject esistente = AssetDatabase.LoadAssetAtPath<GameObject>(PercorsoScatola);
        if (esistente != null) return esistente.GetComponent<Scatola>();

        Vector3 misura = new Vector3(0.5f, 0.35f, 0.4f);
        GameObject modello = new GameObject("Scatola");
        modello.AddComponent<BoxCollider>().size = misura;

        Rigidbody rb = modello.AddComponent<Rigidbody>();
        rb.mass = 3f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        PreparaCucina.Imposta(modello.AddComponent<OggettoRaccoglibile>(), "tipo", "scatola");

        Mesh cubo = PreparaCucina.MeshBase(PrimitiveType.Cube);
        Transform t = modello.transform;
        PreparaCucina.AggiungiForma(t, cubo, PreparaCucina.CreaMateriale("Cartone", new Color(0.68f, 0.52f, 0.34f)), Vector3.zero, misura);
        Transform nastro = PreparaCucina.AggiungiForma(t, cubo, PreparaCucina.CreaMateriale("Nastro", Color.white),
            Vector3.zero, new Vector3(0.09f, misura.y + 0.004f, misura.z + 0.004f));

        // Etichette: davanti, dietro e sopra
        Vector2 foglio = new Vector2(480f, 200f);
        Text[] etichette =
        {
            PreparaIngresso.CreaScritta(t, new Vector3(0f, 0f, -misura.z / 2f - 0.005f), Quaternion.identity, foglio, 62, ""),
            PreparaIngresso.CreaScritta(t, new Vector3(0f, 0f, misura.z / 2f + 0.005f), Quaternion.Euler(0f, 180f, 0f), foglio, 62, ""),
            PreparaIngresso.CreaScritta(t, new Vector3(0f, misura.y / 2f + 0.005f, 0f), Quaternion.Euler(90f, 0f, 0f), foglio, 62, "")
        };
        foreach (Text e in etichette)
        {
            e.verticalOverflow = VerticalWrapMode.Overflow;
            e.gameObject.AddComponent<Outline>().effectColor = Color.black; // Leggibile anche sul nastro chiaro
            e.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
        }

        Scatola scatola = modello.AddComponent<Scatola>();
        PreparaCucina.Imposta(scatola, "nastro", nastro.GetComponent<Renderer>());
        ImpostaElenco(scatola, "etichette", etichette);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(modello, PercorsoScatola);
        UnityEngine.Object.DestroyImmediate(modello);
        return prefab.GetComponent<Scatola>();
    }

    // ---------- Scorte ----------

    private static void CollegaScorte(Catalogo catalogo)
    {
        foreach (Postazione p in PreparaScena.Trova<Postazione>())
        {
            SerializedObject so = new SerializedObject(p);
            if (so.FindProperty("prodotto").objectReferenceValue != null) continue;

            string codice = "";
            IEnumerable<GameObject> pezzi = Enumerable.Empty<GameObject>();
            IEnumerable<GameObject> forme = p.transform.Cast<Transform>().Select(t => t.gameObject);

            if (p is PilaPiadine)
            {
                codice = "piadine";
                pezzi = forme;
            }
            else if (p is RotoloCarta)
            {
                codice = "carta";
                pezzi = forme;
            }
            else if (p is DistributoreIngrediente)
            {
                Ingrediente ingrediente = so.FindProperty("ingrediente").objectReferenceValue as Ingrediente;
                codice = ingrediente != null ? ingrediente.codice : "";
                if (p.name.StartsWith("Vaschetta")) pezzi = forme.Skip(1); // Il primo pezzo è la vaschetta stessa
            }

            Prodotto prodotto = catalogo.TrovaProdotto(codice);
            if (prodotto == null)
            {
                Debug.LogWarning($"Prepara scena: nessun prodotto per la postazione '{p.name}'.", p);
                continue;
            }

            so.FindProperty("prodotto").objectReferenceValue = prodotto;
            so.FindProperty("id").stringValue = Guid.NewGuid().ToString("N");
            so.FindProperty("capacita").intValue = prodotto.quantitaPerScatola * 2;
            so.FindProperty("quantitaIniziale").intValue = prodotto.quantitaPerScatola;
            so.ApplyModifiedProperties();
            ImpostaElenco(p, "pezziVisibili", pezzi.ToArray());
        }

        foreach (Girarrosto g in PreparaScena.Trova<Girarrosto>())
        {
            PreparaCucina.Imposta(g, "prodotto", catalogo.TrovaProdotto("carne"));
        }
    }

    // ---------- Consegne ----------

    private static GestoreConsegne PreparaConsegne(GameObject partita, Scatola scatola)
    {
        // Nelle scene della fase 3 si partiva da zero euro
        SerializedObject soldi = new SerializedObject(partita.GetComponent<Portafoglio>());
        if (soldi.FindProperty("centesimiIniziali").intValue == 0)
        {
            soldi.FindProperty("centesimiIniziali").intValue = 5000;
            soldi.ApplyModifiedProperties();
        }

        GestoreConsegne esistente = partita.GetComponent<GestoreConsegne>();
        if (esistente != null) return esistente;

        // Sotto la vetrina di destra, fuori dal percorso dei clienti
        Vector3 posizione = new Vector3(3f, 0f, -5.55f);
        PortaLocale porta = PreparaScena.Trova<PortaLocale>().FirstOrDefault();
        if (porta != null) posizione = porta.transform.position + new Vector3(3f, 0f, -0.65f);

        GameObject zona = new GameObject("Zona consegne");
        Undo.RegisterCreatedObjectUndo(zona, "Crea zona consegne");
        zona.transform.position = posizione;

        // Tappeto giallo senza collider, solo per far vedere dove arrivano le scatole
        PreparaCucina.AggiungiForma(zona.transform, PreparaCucina.MeshBase(PrimitiveType.Cube),
            PreparaCucina.CreaMateriale("Zona consegne", new Color(0.85f, 0.68f, 0.1f)), new Vector3(0f, 0.005f, 0f), new Vector3(3.1f, 0.01f, 0.6f));

        GestoreConsegne consegne = Undo.AddComponent<GestoreConsegne>(partita);
        PreparaCucina.Imposta(consegne, "prefabScatola", scatola);
        PreparaCucina.Imposta(consegne, "puntoConsegna", zona.transform);
        return consegne;
    }

    // ---------- Computer ----------

    private static void PreparaComputer(InterfacciaNegozio negozio)
    {
        ComputerOrdini esistente = PreparaScena.Trova<ComputerOrdini>().FirstOrDefault();
        if (esistente != null)
        {
            PreparaCucina.Imposta(esistente, "negozio", negozio); // La schermata può essere stata rifatta
            return;
        }

        // Nell'angolo in fondo a sinistra, con lo schermo verso la sala
        Vector3 posizione = new Vector3(-3.8f, 0f, 6.45f);
        if (PreparaIngresso.Ingombro("Muro_Sinistra", out Bounds sinistra) && PreparaIngresso.Ingombro("Muro_Fondo", out Bounds fondo))
        {
            posizione = new Vector3(sinistra.max.x + 1f, 0f, fondo.min.z - 0.4f);
        }

        GameObject scrivania = new GameObject("Computer");
        Undo.RegisterCreatedObjectUndo(scrivania, "Crea computer");
        scrivania.transform.position = posizione;
        Transform t = scrivania.transform;

        Mesh cubo = PreparaCucina.MeshBase(PrimitiveType.Cube);
        Material legno = PreparaCucina.CreaMateriale("Legno", new Color(0.5f, 0.34f, 0.2f));
        Material scuro = PreparaCucina.CreaMateriale("Telaio", new Color(0.13f, 0.14f, 0.15f));
        Material schermo = PreparaCucina.CreaMateriale("Schermo", new Color(0.25f, 0.55f, 0.8f));

        PreparaCucina.AggiungiForma(t, cubo, legno, new Vector3(0f, 0.73f, 0f), new Vector3(1.2f, 0.05f, 0.65f));
        PreparaCucina.AggiungiForma(t, cubo, legno, new Vector3(-0.57f, 0.355f, 0f), new Vector3(0.05f, 0.71f, 0.6f));
        PreparaCucina.AggiungiForma(t, cubo, legno, new Vector3(0.57f, 0.355f, 0f), new Vector3(0.05f, 0.71f, 0.6f));
        PreparaCucina.AggiungiForma(t, cubo, scuro, new Vector3(0f, 0.765f, 0.15f), new Vector3(0.26f, 0.02f, 0.18f)); // Base
        PreparaCucina.AggiungiForma(t, cubo, scuro, new Vector3(0f, 0.86f, 0.17f), new Vector3(0.05f, 0.2f, 0.04f));  // Collo
        PreparaCucina.AggiungiForma(t, cubo, scuro, new Vector3(0f, 1.1f, 0.15f), new Vector3(0.64f, 0.4f, 0.04f));
        PreparaCucina.AggiungiForma(t, cubo, schermo, new Vector3(0f, 1.1f, 0.128f), new Vector3(0.6f, 0.36f, 0.005f));
        PreparaCucina.AggiungiForma(t, cubo, scuro, new Vector3(0f, 0.765f, -0.12f), new Vector3(0.44f, 0.02f, 0.15f)); // Tastiera
        PreparaIngresso.CreaScritta(t, new Vector3(0f, 1.1f, 0.122f), Quaternion.identity, new Vector2(580f, 340f), 70, "KEBAB\nFORNITURE");

        BoxCollider piano = scrivania.AddComponent<BoxCollider>();
        piano.center = new Vector3(0f, 0.38f, 0f);
        piano.size = new Vector3(1.2f, 0.76f, 0.65f);
        BoxCollider monitor = scrivania.AddComponent<BoxCollider>();
        monitor.center = new Vector3(0f, 1.03f, 0.15f);
        monitor.size = new Vector3(0.64f, 0.54f, 0.08f);

        PreparaCucina.Imposta(scrivania.AddComponent<ComputerOrdini>(), "negozio", negozio);
    }

    // ---------- Schermata ----------

    private static InterfacciaNegozio PreparaSchermata(Catalogo catalogo, GestoreConsegne consegne, ModalitaArredo modalita, ModalitaPittura pittura)
    {
        Canvas canvas = PreparaScena.Trova<Canvas>().FirstOrDefault(c => c.name == "Canvas");
        if (canvas == null) return null;

        // L'interfaccia si adatta alla finestra: prima, in una finestra piccola, i pannelli venivano tagliati
        CanvasScaler scala = canvas.GetComponent<CanvasScaler>();
        if (scala != null && scala.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
        {
            Undo.RecordObject(scala, "Scala interfaccia");
            scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scala.referenceResolution = new Vector2(1280f, 720f);
            scala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        InterfacciaNegozio negozio = canvas.GetComponent<InterfacciaNegozio>();
        if (negozio != null)
        {
            if (new SerializedObject(negozio).FindProperty("schedaMenu").objectReferenceValue != null) return negozio;

            // Schermata vecchia, senza la scheda del menu: va rifatta
            Transform vecchia = canvas.transform.Find("Negozio");
            if (vecchia != null) Undo.DestroyObjectImmediate(vecchia.gameObject);
            Undo.DestroyObjectImmediate(negozio);
        }

        Vector2 centro = new Vector2(0.5f, 0.5f);
        Vector2 altoSinistra = new Vector2(0f, 1f);

        GameObject pannello = new GameObject("Negozio", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(pannello, "Crea negozio");
        PreparaClienti.Posiziona(pannello, canvas.transform, centro, Vector2.zero, MisuraPannello);
        pannello.AddComponent<Image>().color = new Color(0.09f, 0.12f, 0.15f, 0.97f);
        Transform p = pannello.transform;

        Button merce = CreaBottone(p, "Scheda merce", altoSinistra, new Vector2(30f, -20f), new Vector2(110f, 40f), "Merce", new Color(0.2f, 0.4f, 0.6f));
        Button arredi = CreaBottone(p, "Scheda arredi", altoSinistra, new Vector2(148f, -20f), new Vector2(110f, 40f), "Arredi", new Color(0.2f, 0.4f, 0.6f));
        Button finiture = CreaBottone(p, "Scheda finiture", altoSinistra, new Vector2(384f, -20f), new Vector2(190f, 40f), "Muri e pavimenti", new Color(0.2f, 0.4f, 0.6f));
        Button menu = CreaBottone(p, "Scheda menu", altoSinistra, new Vector2(266f, -20f), new Vector2(110f, 40f), "Menu", new Color(0.2f, 0.4f, 0.6f));
        Button gestione = CreaBottone(p, "Scheda gestione", altoSinistra, new Vector2(582f, -20f), new Vector2(120f, 40f), "Gestione", new Color(0.2f, 0.4f, 0.6f));
        Text saldo = PreparaClienti.Testo(p, "Saldo", Vector2.one, new Vector2(-30f, -20f), new Vector2(300f, 40f), 17, TextAnchor.MiddleRight);

        Transform schedaMerce = CreaScheda(p, "Merce");
        Transform schedaArredi = CreaScheda(p, "Arredi");
        Transform schedaFiniture = CreaScheda(p, "Finiture");
        Transform schedaGestione = CreaScheda(p, "Gestione");
        CreaGestione(schedaGestione, consegne.gameObject);
        Transform schedaMenu = CreaScheda(p, "Menu");
        CreaMenu(schedaMenu, consegne.GetComponent<Listino>());
        CartaProdotto cartaProdotto = CreaCartaProdotto(CreaGriglia(schedaMerce, new Vector2(235f, 236f), 4));
        CartaArredo cartaArredo = CreaCartaArredo(CreaGriglia(schedaArredi, new Vector2(186f, 236f), 5), "Piazza");
        CartaArredo cartaFinitura = CreaCartaArredo(CreaGriglia(schedaFiniture, new Vector2(186f, 236f), 5), "Usa");
        PreparaClienti.Testo(schedaArredi, "Nota", Vector2.zero, new Vector2(30f, 25f), new Vector2(640f, 50f), 18, TextAnchor.MiddleLeft)
            .text = "Scegli dove metterlo: paghi solo quando lo piazzi.";
        PreparaClienti.Testo(schedaFiniture, "Nota", Vector2.zero, new Vector2(30f, 25f), new Vector2(640f, 50f), 18, TextAnchor.MiddleLeft)
            .text = "Guarda la superficie e tieni premuto il click: paghi in base ai metri quadri.";

        Text totale = PreparaClienti.Testo(schedaMerce, "Totale", Vector2.zero, new Vector2(30f, 25f), new Vector2(480f, 50f), 24, TextAnchor.MiddleLeft);
        Button ordina = CreaBottone(schedaMerce, "Ordina", new Vector2(1f, 0f), new Vector2(-190f, 25f), new Vector2(150f, 50f), "Ordina", new Color(0.16f, 0.55f, 0.25f));
        Button chiudi = CreaBottone(p, "Chiudi", new Vector2(1f, 0f), new Vector2(-30f, 25f), new Vector2(150f, 50f), "Chiudi [E]", new Color(0.35f, 0.38f, 0.42f));
        pannello.SetActive(false);

        negozio = Undo.AddComponent<InterfacciaNegozio>(canvas.gameObject);
        PreparaCucina.Imposta(negozio, "catalogo", catalogo);
        PreparaCucina.Imposta(negozio, "portafoglio", consegne.GetComponent<Portafoglio>());
        PreparaCucina.Imposta(negozio, "consegne", consegne);
        PreparaCucina.Imposta(negozio, "modalitaArredo", modalita);
        PreparaCucina.Imposta(negozio, "modalitaPittura", pittura);
        PreparaCucina.Imposta(negozio, "bottoneFiniture", finiture);
        PreparaCucina.Imposta(negozio, "schedaFiniture", schedaFiniture.gameObject);
        PreparaCucina.Imposta(negozio, "modelloFinitura", cartaFinitura);
        PreparaCucina.Imposta(negozio, "reputazione", consegne.GetComponent<Reputazione>());
        PreparaCucina.Imposta(negozio, "bottoneGestione", gestione);
        PreparaCucina.Imposta(negozio, "schedaGestione", schedaGestione.gameObject);
        PreparaCucina.Imposta(negozio, "bottoneMenu", menu);
        PreparaCucina.Imposta(negozio, "schedaMenu", schedaMenu.gameObject);
        PreparaCucina.Imposta(negozio, "bottoneMerce", merce);
        PreparaCucina.Imposta(negozio, "bottoneArredi", arredi);
        PreparaCucina.Imposta(negozio, "schedaMerce", schedaMerce.gameObject);
        PreparaCucina.Imposta(negozio, "schedaArredi", schedaArredi.gameObject);
        PreparaCucina.Imposta(negozio, "modelloProdotto", cartaProdotto);
        PreparaCucina.Imposta(negozio, "modelloArredo", cartaArredo);
        PreparaCucina.Imposta(negozio, "pannello", pannello);
        PreparaCucina.Imposta(negozio, "testoSaldo", saldo);
        PreparaCucina.Imposta(negozio, "testoTotale", totale);
        PreparaCucina.Imposta(negozio, "bottoneOrdina", ordina);
        PreparaCucina.Imposta(negozio, "bottoneChiudi", chiudi);
        return negozio;
    }

    /// <summary>Una riga per piatto: nome, prezzo con i pulsanti, giudizio e interruttore.</summary>
    private static void CreaMenu(Transform scheda, Listino listino)
    {
        Vector2 altoSinistra = new Vector2(0f, 1f);
        Color blu = new Color(0.2f, 0.4f, 0.6f);
        GameObject go = new GameObject("Modello riga menu", typeof(RectTransform));
        PreparaClienti.Posiziona(go, scheda, altoSinistra, new Vector2(30f, -85f), new Vector2(980f, 90f));
        go.AddComponent<Image>().color = fondoCarta;
        Transform t = go.transform;

        Text nome = PreparaClienti.Testo(t, "Nome", altoSinistra, new Vector2(18f, -8f), new Vector2(380f, 30f), 22, TextAnchor.MiddleLeft);
        nome.fontStyle = FontStyle.Bold;
        Text dettagli = PreparaClienti.Testo(t, "Dettagli", altoSinistra, new Vector2(18f, -40f), new Vector2(400f, 46f), 16, TextAnchor.UpperLeft);
        Button meno = CreaBottone(t, "Meno", altoSinistra, new Vector2(430f, -22f), new Vector2(46f, 46f), "-", blu);
        Text prezzo = PreparaClienti.Testo(t, "Prezzo", altoSinistra, new Vector2(482f, -14f), new Vector2(136f, 36f), 24, TextAnchor.MiddleCenter);
        prezzo.fontStyle = FontStyle.Bold;
        Text giudizio = PreparaClienti.Testo(t, "Giudizio", altoSinistra, new Vector2(482f, -50f), new Vector2(136f, 24f), 16, TextAnchor.MiddleCenter);
        Button piu = CreaBottone(t, "Piu", altoSinistra, new Vector2(624f, -22f), new Vector2(46f, 46f), "+", blu);
        Button interruttore = CreaBottone(t, "Interruttore", altoSinistra, new Vector2(820f, -22f), new Vector2(142f, 46f), "In vendita", verde);

        RigaMenu riga = go.AddComponent<RigaMenu>();
        PreparaCucina.Imposta(riga, "testoNome", nome);
        PreparaCucina.Imposta(riga, "testoDettagli", dettagli);
        PreparaCucina.Imposta(riga, "testoPrezzo", prezzo);
        PreparaCucina.Imposta(riga, "testoGiudizio", giudizio);
        PreparaCucina.Imposta(riga, "meno", meno);
        PreparaCucina.Imposta(riga, "piu", piu);
        PreparaCucina.Imposta(riga, "interruttore", interruttore);
        PreparaCucina.Imposta(riga, "testoInterruttore", interruttore.GetComponentInChildren<Text>());

        Text effetto = PreparaClienti.Testo(scheda, "Effetto", altoSinistra, new Vector2(30f, -492f), new Vector2(980f, 60f), 18, TextAnchor.UpperLeft);
        SchedaMenu menu = scheda.gameObject.AddComponent<SchedaMenu>();
        PreparaCucina.Imposta(menu, "listino", listino);
        PreparaCucina.Imposta(menu, "modelloRiga", riga);
        PreparaCucina.Imposta(menu, "testoEffetto", effetto);
    }

    /// <summary>A sinistra reputazione e recensioni, a destra personale ed espansioni.</summary>
    private static void CreaGestione(Transform scheda, GameObject partita)
    {
        Vector2 altoSinistra = new Vector2(0f, 1f);
        Text titolo = PreparaClienti.Testo(scheda, "Reputazione", altoSinistra, new Vector2(30f, -85f), new Vector2(470f, 40f), 24, TextAnchor.MiddleLeft);
        titolo.fontStyle = FontStyle.Bold;
        Text recensioni = PreparaClienti.Testo(scheda, "Recensioni", altoSinistra, new Vector2(30f, -135f), new Vector2(450f, 420f), 18, TextAnchor.UpperLeft);

        Vector2 altoDestra = Vector2.one;
        GameObject go = new GameObject("Modello riga gestione", typeof(RectTransform));
        PreparaClienti.Posiziona(go, scheda, altoDestra, new Vector2(-25f, -80f), new Vector2(510f, 90f));
        go.AddComponent<Image>().color = fondoCarta;
        Text nome = PreparaClienti.Testo(go.transform, "Nome", altoSinistra, new Vector2(14f, -6f), new Vector2(350f, 28f), 20, TextAnchor.MiddleLeft);
        nome.fontStyle = FontStyle.Bold;
        Text dettagli = PreparaClienti.Testo(go.transform, "Dettagli", altoSinistra, new Vector2(14f, -36f), new Vector2(360f, 48f), 16, TextAnchor.UpperLeft);
        dettagli.color = testoSpento;
        Button bottone = CreaBottone(go.transform, "Bottone", new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(110f, 42f), "Assumi", verde);

        RigaGestione riga = go.AddComponent<RigaGestione>();
        PreparaCucina.Imposta(riga, "testoNome", nome);
        PreparaCucina.Imposta(riga, "testoDettagli", dettagli);
        PreparaCucina.Imposta(riga, "bottone", bottone);
        PreparaCucina.Imposta(riga, "testoBottone", bottone.GetComponentInChildren<Text>());

        SchedaGestione gestione = scheda.gameObject.AddComponent<SchedaGestione>();
        PreparaCucina.Imposta(gestione, "reputazione", partita.GetComponent<Reputazione>());
        PreparaCucina.Imposta(gestione, "personale", partita.GetComponent<GestorePersonale>());
        PreparaCucina.Imposta(gestione, "traguardi", partita.GetComponent<GestoreTraguardi>());
        PreparaCucina.Imposta(gestione, "portafoglio", partita.GetComponent<Portafoglio>());
        PreparaCucina.Imposta(gestione, "testoReputazione", titolo);
        PreparaCucina.Imposta(gestione, "testoRecensioni", recensioni);
        PreparaCucina.Imposta(gestione, "modelloRiga", riga);
        ImpostaElenco(gestione, "espansioni", PreparaScena.Trova<Espansione>().OrderBy(e => e.Prezzo).ToArray());
    }

    /// <summary>Contenitore vuoto grande come il pannello.</summary>
    private static Transform CreaScheda(Transform pannello, string nome)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        PreparaClienti.Posiziona(go, pannello, new Vector2(0.5f, 0.5f), Vector2.zero, MisuraPannello);
        return go.transform;
    }

    /// <summary>Griglia che si scorre con la rotella. Restituisce il contenitore delle carte.</summary>
    private static Transform CreaGriglia(Transform scheda, Vector2 misuraCarta, int colonne)
    {
        Vector2 alto = new Vector2(0.5f, 1f);

        GameObject vista = new GameObject("Vista", typeof(RectTransform));
        PreparaClienti.Posiziona(vista, scheda, alto, new Vector2(0f, -75f), new Vector2(1000f, 496f));
        vista.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.15f); // Serve anche a ricevere la rotella
        vista.AddComponent<RectMask2D>();

        GameObject contenuto = new GameObject("Contenuto", typeof(RectTransform));
        PreparaClienti.Posiziona(contenuto, vista.transform, alto, Vector2.zero, new Vector2(1000f, 496f));

        GridLayoutGroup griglia = contenuto.AddComponent<GridLayoutGroup>();
        griglia.cellSize = misuraCarta;
        griglia.spacing = new Vector2(8f, 8f);
        griglia.padding = new RectOffset(8, 8, 8, 8);
        griglia.childAlignment = TextAnchor.UpperCenter;
        griglia.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        griglia.constraintCount = colonne;
        contenuto.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scorrimento = vista.AddComponent<ScrollRect>();
        scorrimento.viewport = vista.GetComponent<RectTransform>();
        scorrimento.content = contenuto.GetComponent<RectTransform>();
        scorrimento.horizontal = false;
        scorrimento.movementType = ScrollRect.MovementType.Clamped;
        scorrimento.scrollSensitivity = 40f;
        return contenuto.transform;
    }

    /// <summary>Riquadro con l'immagine, uguale per merce e arredi.</summary>
    private static Transform CreaCarta(Transform griglia, string nome, Vector2 misura, float latoImmagine, out RawImage immagine)
    {
        Vector2 alto = new Vector2(0.5f, 1f);
        GameObject carta = new GameObject(nome, typeof(RectTransform));
        PreparaClienti.Posiziona(carta, griglia, alto, Vector2.zero, misura);
        carta.AddComponent<Image>().color = fondoCarta;

        GameObject fondo = new GameObject("Fondo", typeof(RectTransform));
        PreparaClienti.Posiziona(fondo, carta.transform, alto, new Vector2(0f, -8f), new Vector2(misura.x - 16f, latoImmagine + 8f));
        Image colore = fondo.AddComponent<Image>();
        colore.color = fondoImmagine;
        colore.raycastTarget = false;

        GameObject go = new GameObject("Immagine", typeof(RectTransform));
        PreparaClienti.Posiziona(go, fondo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(latoImmagine, latoImmagine));
        immagine = go.AddComponent<RawImage>();
        immagine.raycastTarget = false;
        return carta.transform;
    }

    private static CartaProdotto CreaCartaProdotto(Transform griglia)
    {
        Vector2 misura = new Vector2(235f, 236f);
        Vector2 alto = new Vector2(0.5f, 1f);
        Vector2 basso = new Vector2(0.5f, 0f);
        Transform c = CreaCarta(griglia, "Modello prodotto", misura, 104f, out RawImage immagine);

        Text nome = PreparaClienti.Testo(c, "Nome", alto, new Vector2(0f, -124f), new Vector2(220f, 26f), 20, TextAnchor.MiddleCenter);
        nome.fontStyle = FontStyle.Bold;
        Text prezzo = PreparaClienti.Testo(c, "Prezzo", alto, new Vector2(0f, -149f), new Vector2(225f, 22f), 16, TextAnchor.MiddleCenter);
        Text scorta = PreparaClienti.Testo(c, "Scorta", alto, new Vector2(0f, -170f), new Vector2(225f, 20f), 15, TextAnchor.MiddleCenter);
        scorta.color = testoSpento;

        Color grigio = new Color(0.28f, 0.33f, 0.38f);
        Button meno = CreaBottone(c, "Meno", basso, new Vector2(-55f, 8f), new Vector2(46f, 34f), "-", grigio);
        Text quantita = PreparaClienti.Testo(c, "Quantita", basso, new Vector2(0f, 8f), new Vector2(50f, 34f), 22, TextAnchor.MiddleCenter);
        Button piu = CreaBottone(c, "Piu", basso, new Vector2(55f, 8f), new Vector2(46f, 34f), "+", grigio);

        CartaProdotto carta = c.gameObject.AddComponent<CartaProdotto>();
        PreparaCucina.Imposta(carta, "immagine", immagine);
        PreparaCucina.Imposta(carta, "testoNome", nome);
        PreparaCucina.Imposta(carta, "testoPrezzo", prezzo);
        PreparaCucina.Imposta(carta, "testoScorta", scorta);
        PreparaCucina.Imposta(carta, "testoQuantita", quantita);
        PreparaCucina.Imposta(carta, "bottoneMeno", meno);
        PreparaCucina.Imposta(carta, "bottonePiu", piu);
        return carta;
    }

    private static CartaArredo CreaCartaArredo(Transform griglia, string scritta)
    {
        Vector2 misura = new Vector2(186f, 236f);
        Vector2 alto = new Vector2(0.5f, 1f);
        Transform c = CreaCarta(griglia, "Modello arredo", misura, 116f, out RawImage immagine);

        Text nome = PreparaClienti.Testo(c, "Nome", alto, new Vector2(0f, -136f), new Vector2(180f, 24f), 16, TextAnchor.MiddleCenter);
        nome.fontStyle = FontStyle.Bold;
        nome.horizontalOverflow = HorizontalWrapMode.Overflow;
        Text prezzo = PreparaClienti.Testo(c, "Prezzo", alto, new Vector2(0f, -162f), new Vector2(180f, 22f), 17, TextAnchor.MiddleCenter);
        Button piazza = CreaBottone(c, "Piazza", new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(130f, 34f), scritta, verde);

        CartaArredo carta = c.gameObject.AddComponent<CartaArredo>();
        PreparaCucina.Imposta(carta, "immagine", immagine);
        PreparaCucina.Imposta(carta, "testoNome", nome);
        PreparaCucina.Imposta(carta, "testoPrezzo", prezzo);
        PreparaCucina.Imposta(carta, "bottonePiazza", piazza);
        return carta;
    }

    public static Button CreaBottone(Transform padre, string nome, Vector2 ancora, Vector2 posizione, Vector2 misura, string scritta, Color colore)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        PreparaClienti.Posiziona(go, padre, ancora, posizione, misura);
        Image sfondo = go.AddComponent<Image>();
        sfondo.color = colore;

        Button bottone = go.AddComponent<Button>();
        bottone.targetGraphic = sfondo;

        // Solo mouse: con la navigazione attiva Invio premerebbe l'ultimo pulsante usato
        Navigation navigazione = bottone.navigation;
        navigazione.mode = Navigation.Mode.None;
        bottone.navigation = navigazione;

        PreparaClienti.Testo(go.transform, "Testo", new Vector2(0.5f, 0.5f), Vector2.zero, misura, 22, TextAnchor.MiddleCenter).text = scritta;
        return bottone;
    }

    // ---------- Utilità ----------

    public static void ImpostaElenco(Component componente, string campo, UnityEngine.Object[] valori)
    {
        SerializedObject so = new SerializedObject(componente);
        SerializedProperty elenco = so.FindProperty(campo);
        elenco.arraySize = valori.Length;
        for (int i = 0; i < valori.Length; i++) elenco.GetArrayElementAtIndex(i).objectReferenceValue = valori[i];
        so.ApplyModifiedProperties();
    }
}
