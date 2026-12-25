using UnityEngine;

/// <summary>Movimento e visuale in prima persona.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour, ISalvabile
{
    [Header("Movimento")]
    public float speed = 5f;
    public float gravity = -9.81f;

    [Header("Visuale Mouse")]
    public Transform playerCamera;
    public float mouseSensitivity = 2f;

    private CharacterController controller;
    private float verticalVelocity;
    private float xRotation;

    private const float DistanzaPassi = 1.7f; // Metri tra un passo e l'altro
    private float metriDalPasso;

    /// <summary>Il giocatore in scena, oppure null.</summary>
    public static PlayerMovement Attuale { get; private set; }
    public CharacterController Controller => controller;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => Attuale = null;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        Attuale = this;
    }

    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    private void Start()
    {
        // All'avvio può esserci il menu iniziale, che usa il mouse
        if (!InputGioco.MenuAperto) BloccaCursore();
    }

    private void Update()
    {
        // Tornando da un'altra finestra il mouse può essere libero: un click lo blocca di nuovo
        if (!InputGioco.MenuAperto && Cursor.lockState != CursorLockMode.Locked && InputGioco.ClickPremuto) BloccaCursore();

        bool comandiAttivi = !InputGioco.MenuAperto && Cursor.lockState == CursorLockMode.Locked;
        if (comandiAttivi) Guarda(InputGioco.Visuale * (mouseSensitivity * Impostazioni.Sensibilita / 10f));
        Muovi(comandiAttivi ? InputGioco.Movimento : Vector2.zero);
    }

    private void Guarda(Vector2 delta)
    {
        // Su e giù muove solo la telecamera, con un limite per non ribaltare la testa
        xRotation = Mathf.Clamp(xRotation - delta.y, -80f, 80f);
        if (playerCamera != null) playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Destra e sinistra ruota tutto il corpo
        transform.Rotate(Vector3.up * delta.x);
    }

    private void Muovi(Vector2 direzione)
    {
        // A terra una piccola spinta verso il basso tiene il giocatore incollato al pavimento
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocita = (transform.right * direzione.x + transform.forward * direzione.y) * speed;
        velocita.y = verticalVelocity;
        Vector3 prima = transform.position;
        controller.Move(velocita * Time.deltaTime);
        SuonaPassi(transform.position - prima);
    }

    /// <summary>Conta i metri percorsi davvero: contro un muro non si sentono passi.</summary>
    private void SuonaPassi(Vector3 spostamento)
    {
        spostamento.y = 0f;
        if (!controller.isGrounded || spostamento.sqrMagnitude < 0.000001f) return;

        metriDalPasso += spostamento.magnitude;
        if (metriDalPasso < DistanzaPassi) return;
        metriDalPasso = 0f;
        GestoreSuoni.Riproduci(Suono.Passo);
    }

    private static void BloccaCursore()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // ---------- Salvataggio ----------

    public void Salva(DatiSalvataggio dati)
    {
        dati.posizioneGiocatore = transform.position;
        dati.rotazioneCorpo = transform.eulerAngles.y;
        dati.rotazioneTesta = xRotation;
    }

    public void Carica(DatiSalvataggio dati)
    {
        // Il CharacterController va spento, altrimenti annulla lo spostamento
        controller.enabled = false;
        transform.SetPositionAndRotation(dati.posizioneGiocatore, Quaternion.Euler(0f, dati.rotazioneCorpo, 0f));
        controller.enabled = true;

        verticalVelocity = 0f;
        xRotation = dati.rotazioneTesta;
        if (playerCamera != null) playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }
}
