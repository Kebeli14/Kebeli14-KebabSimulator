using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Unico punto del gioco che legge i comandi (nuovo Input System).
/// Usa la mappa "Player" del file InputSystem_Actions: per cambiare un tasto
/// basta modificare quel file, senza toccare gli altri script.
/// </summary>
public static class InputGioco
{
    // Il vecchio Input.GetAxis("Mouse X") applicava questa scala al movimento del mouse:
    // la manteniamo così la sensibilità impostata nell'Inspector resta la stessa.
    private const float ScalaMouse = 0.05f;

    // Velocità della visuale con la levetta del gamepad (non dipende dagli FPS).
    private const float ScalaLevetta = 60f;

    private static InputAction movimento;
    private static InputAction visuale;
    private static InputAction interagisci;

    private static bool menuAperto;
    private static int frameChiusuraMenu;

    // Nel progetto il Domain Reload è disattivato: le variabili statiche
    // sopravvivono tra un Play e l'altro, quindi vanno azzerate a mano.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera()
    {
        movimento = null;
        visuale = null;
        interagisci = null;
        menuAperto = false;
        frameChiusuraMenu = -1;
    }

    /// <summary>
    /// Vero mentre una schermata usa il mouse. Vale anche per il frame in cui si chiude,
    /// così lo stesso tasto non viene letto due volte.
    /// </summary>
    public static bool MenuAperto => menuAperto || Time.frameCount == frameChiusuraMenu;

    public static void ApriMenu()
    {
        menuAperto = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void ChiudiMenu()
    {
        menuAperto = false;
        frameChiusuraMenu = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>Direzione WASD o levetta sinistra, con lunghezza massima 1.</summary>
    public static Vector2 Movimento
    {
        get
        {
            return Prepara() ? Vector2.ClampMagnitude(movimento.ReadValue<Vector2>(), 1f) : Vector2.zero;
        }
    }

    /// <summary>Rotazione della visuale in questo frame, prima della sensibilità.</summary>
    public static Vector2 Visuale
    {
        get
        {
            if (!Prepara()) return Vector2.zero;

            Vector2 valore = visuale.ReadValue<Vector2>();
            bool daMouse = visuale.activeControl?.device is Pointer;
            return valore * (daMouse ? ScalaMouse : ScalaLevetta * Time.deltaTime);
        }
    }

    /// <summary>
    /// Vero nel frame in cui si preme E. WasPressedThisFrame ignora l'opzione "Hold"
    /// dell'azione Interact, quindi non serve tenere premuto.
    /// </summary>
    public static bool InteragisciPremuto => Prepara() && interagisci.WasPressedThisFrame();

    public static bool SalvaPremuto => !MenuAperto && Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame;
    public static bool CaricaPremuto => !MenuAperto && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame;
    public static bool ClickTenuto => Mouse.current != null && Mouse.current.leftButton.isPressed;
    public static bool ConfermaPremuto => Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;

    // Modalità arredo
    public static bool ArredoPremuto => Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
    public static bool RuotaPremuto => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
    public static bool ColorePremuto => Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
    public static bool VendiPremuto => Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;
    public static bool SenzaGriglia => Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
    public static bool ClickDestroPremuto => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

    /// <summary>-1, 0 o 1: conta gli scatti, non la velocità, che cambia da mouse a mouse.</summary>
    public static int Rotella
    {
        get
        {
            float y = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            return y > 0f ? 1 : y < 0f ? -1 : 0;
        }
    }

    public static bool EscPremuto => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    public static bool ClickPremuto => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    private static bool Prepara()
    {
        if (movimento != null) return true;

        InputActionAsset azioni = InputSystem.actions;
        if (azioni == null)
        {
            Debug.LogError("InputGioco: nessun file di azioni in Project Settings > Input System Package.");
            return false;
        }

        InputActionMap mappa = azioni.FindActionMap("Player", true);
        mappa.Enable();
        visuale = mappa.FindAction("Look", true);
        interagisci = mappa.FindAction("Interact", true);
        movimento = mappa.FindAction("Move", true);
        return true;
    }
}
