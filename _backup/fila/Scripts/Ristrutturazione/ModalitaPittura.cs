using UnityEngine;

/// <summary>
/// Rinnova muri e pavimenti con la finitura scelta al computer: si guarda la superficie
/// e si tiene premuto il click. Si paga quando è finita. Solo a locale chiuso.
/// </summary>
public class ModalitaPittura : MonoBehaviour
{
    [SerializeField] private Interazione interazione;
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private GestoreClienti clienti;

    [SerializeField] private float distanzaMassima = 6f;

    [Tooltip("Metri quadri dipinti in un secondo.")]
    [SerializeField, Min(1f)] private float metriAlSecondo = 18f;

    private const float TempoMinimo = 1.2f;
    private const float PausaSuono = 0.42f;

    private Finitura finitura; // null = modalità spenta
    private SuperficieRinnovabile corrente;
    private float avanzamento;
    private float prossimoSuono;
    private bool attendeRilascio; // Dopo aver finito serve un click nuovo

    private void OnEnable() => GestoreSalvataggio.InizioCaricamento += Esci;
    private void OnDisable() => GestoreSalvataggio.InizioCaricamento -= Esci;

    /// <summary>Chiamato dal catalogo.</summary>
    public void Inizia(Finitura f)
    {
        string motivo = null;
        if (giornata.StatoAttuale != GestoreGiornata.Stato.Chiuso) motivo = "Puoi rinnovare solo a locale chiuso";
        else if (clienti.CiSonoClienti) motivo = "Aspetta che escano gli ultimi clienti";
        else if (interazione.HaOggettoInMano) motivo = "Prima posa quello che hai in mano";

        if (motivo != null)
        {
            Notifiche.MostraErrore(motivo);
            return;
        }

        finitura = f;
        attendeRilascio = true;
    }

    public void Esci()
    {
        if (finitura == null) return;
        Interrompi();
        finitura = null;
        interazione.TestoModalita = null;
    }

    private void Update()
    {
        if (finitura == null || InputGioco.MenuAperto || Cursor.lockState != CursorLockMode.Locked) return;

        if (InputGioco.ClickDestroPremuto)
        {
            Esci();
            return;
        }

        if (!InputGioco.ClickTenuto) attendeRilascio = false;

        SuperficieRinnovabile mirata = Mirata();
        if (mirata != corrente)
        {
            Interrompi();
            corrente = mirata;
        }

        string testo = finitura.nome + "\n";
        if (corrente == null)
        {
            testo += finitura.tipo == TipoSuperficie.Muro ? "Guarda un muro" : "Guarda il pavimento";
        }
        else if (corrente.Finitura == finitura)
        {
            testo += "Qui c'è già";
        }
        else
        {
            int costo = corrente.Costo(finitura);
            testo += Mathf.RoundToInt(corrente.Area) + " m²  =  " + Euro.Formatta(costo) + "\n";
            testo += avanzamento > 0f ? Mathf.RoundToInt(avanzamento * 100f) + "%" : "[Click] Tieni premuto";
            Lavora(costo);
        }
        interazione.TestoModalita = testo + "\n[Click destro] Basta così";
    }

    private SuperficieRinnovabile Mirata()
    {
        Transform occhi = interazione.transform;
        if (!Physics.Raycast(occhi.position, occhi.forward, out RaycastHit colpito, distanzaMassima,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;

        // Una macchia non deve impedire di dipingere il muro su cui si trova
        Macchia macchia = colpito.collider.GetComponent<Macchia>();
        if (macchia != null && !Physics.Raycast(colpito.point + occhi.forward * 0.03f, occhi.forward, out colpito, 0.3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;

        SuperficieRinnovabile s = colpito.collider.GetComponent<SuperficieRinnovabile>();
        return s != null && s.Tipo == finitura.tipo ? s : null;
    }

    private void Lavora(int costo)
    {
        if (attendeRilascio) return;
        if (!InputGioco.ClickTenuto)
        {
            // Lasciando il click il lavoro resta a metà: si può riprendere
            return;
        }

        if (!portafoglio.PuoSpendere(costo))
        {
            Notifiche.MostraErrore("Soldi insufficienti");
            attendeRilascio = true;
            return;
        }

        avanzamento += Time.deltaTime / Mathf.Max(TempoMinimo, corrente.Area / metriAlSecondo);
        corrente.MostraAvanzamento(finitura, avanzamento);

        if (Time.time >= prossimoSuono)
        {
            prossimoSuono = Time.time + PausaSuono;
            GestoreSuoni.Riproduci(finitura.tipo == TipoSuperficie.Muro ? Suono.Rullo : Suono.Posa);
        }

        if (avanzamento < 1f) return;
        portafoglio.Spendi(costo);
        corrente.Applica(finitura);
        GestoreSuoni.Riproduci(Suono.Pulito);
        Notifiche.Mostra(finitura.nome + ": -" + Euro.Formatta(costo));
        avanzamento = 0f;
        attendeRilascio = true;
    }

    private void Interrompi()
    {
        if (corrente != null) corrente.TogliAnteprima();
        corrente = null;
        avanzamento = 0f;
    }
}
