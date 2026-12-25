using System.Collections.Generic;
using UnityEngine;

/// <summary>Pavimento su cui si possono piazzare mobili: il locale e, una volta comprato, il giardino.</summary>
[RequireComponent(typeof(Renderer))]
public class AreaArredabile : MonoBehaviour
{
    private static readonly List<AreaArredabile> aree = new List<AreaArredabile>();
    private Bounds bordi;

    // Serve perché nel progetto il Domain Reload è disattivato
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Azzera() => aree.Clear();

    private void Awake() => bordi = GetComponent<Renderer>().bounds;
    private void OnEnable() => aree.Add(this);
    private void OnDisable() => aree.Remove(this);

    public static bool Contiene(Vector3 punto)
    {
        return aree.Exists(a => punto.x >= a.bordi.min.x && punto.x <= a.bordi.max.x && punto.z >= a.bordi.min.z && punto.z <= a.bordi.max.z);
    }
}
