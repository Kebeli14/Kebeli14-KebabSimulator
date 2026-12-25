using UnityEngine;

/// <summary>
/// Copia solo visiva di un oggetto del catalogo, per esempio il mocio: niente fisica né
/// salvataggio. Le due prese dicono dove vanno le mani di chi lo usa.
/// </summary>
public class AttrezzoInMano
{
    public readonly Transform Radice;
    public readonly Transform PresaDestra;
    public readonly Transform PresaSinistra;

    public AttrezzoInMano(OggettoRaccoglibile modello, Transform padre, float altezzaDestra, float altezzaSinistra)
    {
        Radice = new GameObject(modello.name + " in mano").transform;
        Radice.SetParent(padre, false);

        Transform origine = modello.transform;
        foreach (MeshRenderer r in modello.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.TryGetComponent(out MeshFilter filtro)) continue;
            Transform pezzo = new GameObject(r.name).transform;
            pezzo.SetParent(Radice, false);
            pezzo.localPosition = origine.InverseTransformPoint(r.transform.position);
            pezzo.localRotation = Quaternion.Inverse(origine.rotation) * r.transform.rotation;
            pezzo.localScale = r.transform.lossyScale;
            pezzo.gameObject.AddComponent<MeshFilter>().sharedMesh = filtro.sharedMesh;
            pezzo.gameObject.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
        }

        PresaDestra = CreaPresa("Presa destra", altezzaDestra);
        PresaSinistra = CreaPresa("Presa sinistra", altezzaSinistra);
        Mostra(false);
    }

    private Transform CreaPresa(string nome, float altezza)
    {
        Transform t = new GameObject(nome).transform;
        t.SetParent(Radice, false);
        t.localPosition = new Vector3(0f, altezza, 0f);
        return t;
    }

    public void Mostra(bool visibile) => Radice.gameObject.SetActive(visibile);
}
