using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un posto dove un cliente può sedersi. Sta su un figlio della sedia o della panchina:
/// la sua posizione è il centro del sedile, la freccia blu indica dove guarda chi è seduto.
/// </summary>
public class PostoASedere : MonoBehaviour
{
    [Tooltip("Attivo per le sedie: senza un tavolo pulito davanti non vengono usate.")]
    [SerializeField] private bool serveTavolo = true;

    private static readonly List<PostoASedere> tutti = new List<PostoASedere>();
    private static readonly float[] distanze = { 0.45f, 0.6f, 0.3f }; // Dove cercare il piano del tavolo

    private const float AltezzaMinimaTavolo = 0.1f;  // Rispetto al sedile
    private const float AltezzaMassimaTavolo = 0.45f; // Più in alto è un bancone, non un tavolo
    private const float RaggioPiatto = 0.22f;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => tutti.Clear();

    public static IReadOnlyList<PostoASedere> Tutti => tutti;

    public bool ServeTavolo => serveTavolo;

    /// <summary>Chi lo sta usando o ci sta andando. Torna libero da solo se il cliente sparisce.</summary>
    public Cliente Occupante { get; private set; }

    private OggettoPiazzabile tavoloInUso;

    private void OnEnable() => tutti.Add(this);
    private void OnDisable() => tutti.Remove(this);

    public void Occupa(Cliente cliente)
    {
        Occupante = cliente;
        TrovaTavolo(out _, out tavoloInUso);
    }

    public void Libera()
    {
        Occupante = null;
        tavoloInUso = null;
    }

    public bool Disponibile()
    {
        if (Occupante != null) return false;
        if (!TrovaTavolo(out Vector3 piatto, out OggettoPiazzabile tavolo)) return !serveTavolo;
        return !TavoloOccupato(tavolo) && Pulito(piatto);
    }

    /// <summary>I clienti non si conoscono: nessuno si siede al tavolo di un altro.</summary>
    private static bool TavoloOccupato(OggettoPiazzabile tavolo)
    {
        return tutti.Exists(p => p.Occupante != null && p.tavoloInUso == tavolo);
    }

    /// <summary>Cerca un tavolo davanti al posto. piatto è il punto dove si appoggia il cibo.</summary>
    public bool TrovaTavolo(out Vector3 piatto, out OggettoPiazzabile tavolo)
    {
        foreach (float d in distanze)
        {
            Vector3 sopra = transform.position + transform.forward * d + Vector3.up;
            foreach (RaycastHit h in Physics.RaycastAll(sopra, Vector3.down, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float altezza = h.point.y - transform.position.y;
                if (altezza < AltezzaMinimaTavolo || altezza > AltezzaMassimaTavolo) continue;

                OggettoPiazzabile mobile = h.collider.GetComponentInParent<OggettoPiazzabile>();
                if (mobile == null || !mobile.EPiano) continue;

                piatto = h.point;
                tavolo = mobile;
                return true;
            }
        }

        piatto = Vector3.zero;
        tavolo = null;
        return false;
    }

    /// <summary>Un tavolo con cartacce o altri oggetti davanti al posto va prima sparecchiato.</summary>
    private static bool Pulito(Vector3 piatto)
    {
        foreach (Collider c in Physics.OverlapSphere(piatto, RaggioPiatto, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (c.GetComponentInParent<OggettoRaccoglibile>() != null) return false;
        }
        return true;
    }
}
