using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Anteprima trasparente di uno o più oggetti. Copia solo le forme, senza script né
/// collider, e controlla pezzo per pezzo se si scontrano con qualcosa: così una sedia
/// può infilarsi sotto un tavolo.
/// </summary>
public class Fantasma
{
    private struct Scatola
    {
        public Vector3 centro, meta;
        public Quaternion rotazione;
    }

    // Tolleranza: due mobili possono toccarsi senza risultare sovrapposti
    private const float Tolleranza = 0.01f;

    private readonly GameObject radice = new GameObject("Anteprima arredo");
    private readonly List<Renderer> disegni = new List<Renderer>();
    private readonly List<Scatola> scatole = new List<Scatola>();
    private readonly Collider[] trovati = new Collider[8];

    /// <summary>Ingombro del solo oggetto principale, non ruotato, rispetto alla sua origine.</summary>
    public Bounds Ingombro { get; private set; }

    public Fantasma(Transform principale, IEnumerable<Transform> carico)
    {
        Ingombro = Copia(principale, principale);
        foreach (Transform t in carico) Copia(t, principale);
    }

    private Bounds Copia(Transform sorgente, Transform riferimento)
    {
        Quaternion inversa = Quaternion.Inverse(riferimento.rotation);
        Bounds totale = new Bounds();
        bool primo = true;

        foreach (MeshFilter f in sorgente.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null || !f.gameObject.activeSelf) continue;
            if (f.TryGetComponent(out Renderer originale) && !originale.enabled) continue;

            Transform t = new GameObject("Pezzo").transform;
            t.SetParent(radice.transform, false);
            t.localPosition = inversa * (f.transform.position - riferimento.position);
            t.localRotation = inversa * f.transform.rotation;
            t.localScale = f.transform.lossyScale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
            disegni.Add(t.gameObject.AddComponent<MeshRenderer>());

            Bounds b = f.sharedMesh.bounds;
            Vector3 meta = Vector3.Scale(b.extents, t.localScale);
            Vector3 centro = t.localPosition + t.localRotation * Vector3.Scale(b.center, t.localScale);
            scatole.Add(new Scatola { centro = centro, meta = Riduci(meta), rotazione = t.localRotation });

            for (int i = 0; i < 8; i++)
            {
                Vector3 segno = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                Vector3 angolo = centro + t.localRotation * Vector3.Scale(meta, segno);
                if (primo) totale = new Bounds(angolo, Vector3.zero);
                else totale.Encapsulate(angolo);
                primo = false;
            }
        }
        return totale;
    }

    private static Vector3 Riduci(Vector3 m)
    {
        return new Vector3(Mathf.Max(0.001f, m.x - Tolleranza), Mathf.Max(0.001f, m.y - Tolleranza), Mathf.Max(0.001f, m.z - Tolleranza));
    }

    public void Muovi(Vector3 posizione, Quaternion rotazione) => radice.transform.SetPositionAndRotation(posizione, rotazione);

    public void Mostra(bool visibile) => radice.SetActive(visibile);

    public void Colora(Material materiale)
    {
        foreach (Renderer r in disegni) r.sharedMaterial = materiale;
    }

    public bool SiScontra()
    {
        Transform t = radice.transform;
        foreach (Scatola s in scatole)
        {
            int quanti = Physics.OverlapBoxNonAlloc(t.position + t.rotation * s.centro, s.meta, trovati, t.rotation * s.rotazione,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (quanti > 0) return true;
        }
        return false;
    }

    public void Distruggi() => Object.Destroy(radice);
}
