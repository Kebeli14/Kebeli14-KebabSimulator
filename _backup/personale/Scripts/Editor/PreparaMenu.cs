using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Parte di "Prepara scena" che crea menu iniziale, pausa e impostazioni. Se esiste già non lo tocca.</summary>
public static class PreparaMenu
{
    private const float Colonna = 480f;
    private const float Margine = 40f;
    private const float Largo = Colonna - Margine * 2f;
    private const float PrimaRiga = -230f;
    private const float Passo = 62f;

    private static readonly Vector2 altoSinistra = new Vector2(0f, 1f);
    private static readonly Color blu = new Color(0.2f, 0.4f, 0.6f);
    private static readonly Color verde = new Color(0.16f, 0.55f, 0.25f);
    private static readonly Color grigio = new Color(0.35f, 0.38f, 0.42f);
    private static readonly Color rosso = new Color(0.66f, 0.2f, 0.16f);

    // Dal marciapiede di fronte, sopra la testa dei passanti
    private static readonly Vector3 postoCamera = new Vector3(-6f, 2.9f, -15f);
    private static readonly Vector3 puntoGuardato = new Vector3(-2.3f, 2.7f, -5f);

    public static void Esegui()
    {
        if (PreparaScena.Trova<MenuGioco>().Any()) return;

        Canvas canvasGioco = PreparaScena.Trova<Canvas>().FirstOrDefault(c => c.name == "Canvas");
        Camera giocatore = PreparaScena.Trova<Interazione>().First().GetComponent<Camera>();
        if (canvasGioco == null || giocatore == null)
        {
            Debug.LogError("Prepara scena: per il menu servono il Canvas e la telecamera del giocatore.");
            return;
        }

        PlayerSettings.resizableWindow = true; // Per chi gioca in finestra

        GameObject radice = new GameObject("Menu");
        Undo.RegisterCreatedObjectUndo(radice, "Crea menu");
        Camera camera = CreaCamera(radice.transform, giocatore);
        Canvas canvas = CreaCanvas(radice.transform);

        GameObject velo = Riquadro(canvas.transform, "Velo", Vector2.zero, Vector2.one, 0f, new Color(0f, 0f, 0f, 0.55f));
        Transform colonna = Riquadro(canvas.transform, "Colonna", Vector2.zero, new Vector2(0f, 1f), Colonna, new Color(0.07f, 0.09f, 0.11f, 0.9f)).transform;
        Text titolo = Scritta(colonna, "Titolo", -50f, 120f, 50);
        titolo.fontStyle = FontStyle.Bold;
        titolo.color = new Color(1f, 0.78f, 0.25f);
        titolo.text = "KEBAB\nSIMULATOR";

        MenuGioco menu = radice.AddComponent<MenuGioco>();
        PreparaCucina.Imposta(menu, "salvataggio", PreparaScena.Trova<GestoreSalvataggio>().First());
        PreparaCucina.Imposta(menu, "canvasMenu", canvas);
        PreparaCucina.Imposta(menu, "canvasGioco", canvasGioco);
        PreparaCucina.Imposta(menu, "cameraGiocatore", giocatore);
        PreparaCucina.Imposta(menu, "cameraMenu", camera);
        PreparaCucina.Imposta(menu, "sole", PreparaScena.Trova<Light>().FirstOrDefault(l => l.type == LightType.Directional));
        PreparaCucina.Imposta(menu, "velo", velo);
        PreparaCucina.Imposta(menu, "testoPartita", Scritta(colonna, "Partita", -182f, 32f, 20));

        Text avviso = PreparaClienti.Testo(colonna, "Avviso", Vector2.zero, new Vector2(Margine, 24f), new Vector2(Largo, 64f), 19, TextAnchor.LowerLeft);
        avviso.color = new Color(1f, 0.8f, 0.45f);
        PreparaCucina.Imposta(menu, "testoAvviso", avviso);

        Transform iniziale = Pagina(menu, colonna, "paginaIniziale");
        Bottone(menu, iniziale, "continua", 0, "Continua", verde);
        Bottone(menu, iniziale, "nuovaPartita", 1, "Nuova partita", blu);
        Bottone(menu, iniziale, "impostazioniIniziale", 2, "Impostazioni", blu);
        Bottone(menu, iniziale, "esciIniziale", 3, "Esci", grigio);

        Transform pausa = Pagina(menu, colonna, "paginaPausa");
        Bottone(menu, pausa, "riprendi", 0, "Riprendi", verde);
        Bottone(menu, pausa, "salva", 1, "Salva", blu);
        Bottone(menu, pausa, "carica", 2, "Carica", blu);
        Bottone(menu, pausa, "impostazioniPausa", 3, "Impostazioni", blu);
        Bottone(menu, pausa, "tornaAlMenu", 4, "Torna al menu", grigio);
        Bottone(menu, pausa, "esciPausa", 5, "Esci dal gioco", grigio);

        Transform impostazioni = Pagina(menu, colonna, "paginaImpostazioni");
        Riga(menu, impostazioni, "rigaVolume", 0, "Volume");
        Riga(menu, impostazioni, "rigaMouse", 1, "Mouse");
        Riga(menu, impostazioni, "rigaSchermo", 2, "Schermo");
        Riga(menu, impostazioni, "rigaGrafica", 3, "Grafica");
        Bottone(menu, impostazioni, "indietro", 4, "Indietro", grigio);

        Transform conferma = Pagina(menu, colonna, "paginaConferma");
        Text domanda = Scritta(conferma, "Domanda", PrimaRiga, 170f, 22);
        PreparaCucina.Imposta(menu, "testoConferma", domanda);
        Button si = Bottone(menu, conferma, "conferma", 3, "Conferma", rosso);
        PreparaCucina.Imposta(menu, "testoBottoneConferma", si.GetComponentInChildren<Text>());
        Bottone(menu, conferma, "annulla", 4, "Annulla", grigio);

        // Nell'editor il menu resta nascosto, così non copre la vista Game
        canvas.enabled = false;
        camera.gameObject.SetActive(false);
    }

    private static Camera CreaCamera(Transform padre, Camera giocatore)
    {
        GameObject go = new GameObject("Camera menu");
        go.transform.SetParent(padre, false);
        Camera camera = go.AddComponent<Camera>();
        camera.CopyFrom(giocatore);
        camera.fieldOfView = 52f;

        // Copia anche le opzioni di URP (colori, bordi), così la strada appare uguale
        foreach (Component c in giocatore.GetComponents<Component>())
        {
            if (c == null || c.GetType().Name != "UniversalAdditionalCameraData") continue;
            UnityEditorInternal.ComponentUtility.CopyComponent(c);
            if (go.GetComponent(c.GetType()) != null) UnityEditorInternal.ComponentUtility.PasteComponentValues(go.GetComponent(c.GetType()));
            else UnityEditorInternal.ComponentUtility.PasteComponentAsNew(go);
        }

        go.transform.SetPositionAndRotation(postoCamera, Quaternion.LookRotation(puntoGuardato - postoCamera));
        go.transform.localScale = Vector3.one;
        go.AddComponent<CameraMenu>();
        return camera;
    }

    private static Canvas CreaCanvas(Transform padre)
    {
        GameObject go = new GameObject("Canvas menu", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        go.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // Sopra all'interfaccia di gioco

        CanvasScaler scala = go.AddComponent<CanvasScaler>();
        scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scala.referenceResolution = new Vector2(1280f, 720f);
        scala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    /// <summary>Rettangolo che si allunga tra le due ancore, largo quanto indicato se queste coincidono in orizzontale.</summary>
    private static GameObject Riquadro(Transform padre, string nome, Vector2 da, Vector2 a, float largo, Color colore)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = da;
        rect.anchorMax = a;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(largo, 0f);
        if (colore.a > 0f) go.AddComponent<Image>().color = colore;
        return go;
    }

    private static Transform Pagina(MenuGioco menu, Transform colonna, string campo)
    {
        GameObject pagina = Riquadro(colonna, campo, Vector2.zero, Vector2.one, 0f, Color.clear);
        PreparaCucina.Imposta(menu, campo, pagina);
        return pagina.transform;
    }

    private static Text Scritta(Transform padre, string nome, float y, float alto, int dimensione)
    {
        return PreparaClienti.Testo(padre, nome, altoSinistra, new Vector2(Margine, y), new Vector2(Largo, alto), dimensione, TextAnchor.UpperLeft);
    }

    private static Button Bottone(MenuGioco menu, Transform pagina, string campo, int riga, string scritta, Color colore)
    {
        Button b = PreparaNegozio.CreaBottone(pagina, campo, altoSinistra, new Vector2(Margine, PrimaRiga - Passo * riga), new Vector2(Largo, 52f), scritta, colore);
        PreparaCucina.Imposta(menu, campo, b);
        return b;
    }

    private static void Riga(MenuGioco menu, Transform pagina, string campo, int numero, string nome)
    {
        GameObject go = new GameObject(campo, typeof(RectTransform));
        PreparaClienti.Posiziona(go, pagina, altoSinistra, new Vector2(Margine, PrimaRiga - Passo * numero), new Vector2(Largo, 52f));

        Transform t = go.transform;
        PreparaClienti.Testo(t, "Nome", altoSinistra, Vector2.zero, new Vector2(150f, 52f), 22, TextAnchor.MiddleLeft).text = nome;
        Button meno = PreparaNegozio.CreaBottone(t, "Meno", altoSinistra, new Vector2(150f, -4f), new Vector2(44f, 44f), "<", blu);
        Text valore = PreparaClienti.Testo(t, "Valore", altoSinistra, new Vector2(200f, 0f), new Vector2(150f, 52f), 22, TextAnchor.MiddleCenter);
        Button piu = PreparaNegozio.CreaBottone(t, "Piu", altoSinistra, new Vector2(356f, -4f), new Vector2(44f, 44f), ">", blu);

        RigaImpostazione riga = go.AddComponent<RigaImpostazione>();
        PreparaCucina.Imposta(riga, "testoValore", valore);
        PreparaCucina.Imposta(riga, "meno", meno);
        PreparaCucina.Imposta(riga, "piu", piu);
        PreparaCucina.Imposta(menu, campo, riga);
    }
}
