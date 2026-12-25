using System.Collections;
using UnityEngine;

/// <summary>
/// Porta a vetri tra il locale e il giardino. Si apre da sola quando qualcuno si avvicina.
/// Le ante non hanno collider: quando le raggiungi sono già aperte.
/// </summary>
public class PortaGiardino : MonoBehaviour
{
    [Header("Collegamenti")]
    [SerializeField] private Transform giocatore;
    [SerializeField] private GestoreClienti clienti;
    [SerializeField] private GestorePersonale personale;

    [Tooltip("Cardini delle ante.")]
    [SerializeField] private Transform antaA;
    [SerializeField] private Transform antaB;

    [Header("Movimento")]
    [SerializeField] private float angoloAperta = 95f;
    [SerializeField] private float gradiAlSecondo = 260f;
    [SerializeField] private float distanza = 1.9f;

    [Tooltip("Spazio da tenere libero dai mobili.")]
    [SerializeField] private Bounds passaggio;

    private float angolo;

    private void OnEnable()
    {
        GestoreSalvataggio.FineCaricamento += Controlla;
        Controlla();
    }

    private void OnDisable() => GestoreSalvataggio.FineCaricamento -= Controlla;

    private void Update()
    {
        float prima = angolo;
        angolo = Mathf.MoveTowards(angolo, QualcunoVicino() ? angoloAperta : 0f, gradiAlSecondo * Time.deltaTime);
        if (prima == 0f && angolo != 0f) GestoreSuoni.Riproduci(Suono.PortaApri, transform.position, 1.1f, 0.7f);
        else if (prima != 0f && angolo == 0f) GestoreSuoni.Riproduci(Suono.PortaChiudi, transform.position, 1.1f, 0.7f);

        // Verso il giardino
        antaA.localRotation = Quaternion.Euler(0f, angolo, 0f);
        antaB.localRotation = Quaternion.Euler(0f, -angolo, 0f);
    }

    private bool QualcunoVicino()
    {
        if (Vicino(giocatore)) return true;
        foreach (Cliente c in clienti.InScena)
        {
            // Chi mangia lì accanto non la tiene aperta
            if (c != null && c.StatoAttuale != Cliente.Stato.Seduto && Vicino(c.transform)) return true;
        }
        foreach (Dipendente d in personale.InScena)
        {
            if (d != null && Vicino(d.transform)) return true;
        }
        return false;
    }

    private bool Vicino(Transform t)
    {
        Vector3 d = t.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude < distanza * distanza;
    }

    // ---------- Mobili davanti ----------

    private void Controlla() => StartCoroutine(CercaMobili());

    /// <summary>La porta può comparire dove prima c'era un mobile contro il muro: in quel caso avvisa.</summary>
    private IEnumerator CercaMobili()
    {
        yield return new WaitForSeconds(2.5f); // Dopo il messaggio di acquisto o di caricamento
        foreach (Collider c in Physics.OverlapBox(passaggio.center, passaggio.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (c.GetComponentInParent<OggettoPiazzabile>() == null) continue;
            Notifiche.Mostra("C'è un mobile davanti alla porta del giardino: spostalo con [B]");
            yield break;
        }
    }
}
