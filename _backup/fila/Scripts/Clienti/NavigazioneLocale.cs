using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Calcola all'avvio dove i clienti possono camminare, partendo dai collider della scena.
/// Dopo aver spostato dei mobili basta chiamare Ricostruisci().
/// </summary>
[DefaultExecutionOrder(-50)] // Prima che arrivi qualsiasi cliente
public class NavigazioneLocale : MonoBehaviour
{
    [Tooltip("Area considerata, centrata su questo oggetto.")]
    [SerializeField] private Vector3 dimensioneArea = new Vector3(40f, 10f, 40f);

    [Tooltip("Spazio lasciato tra i clienti e gli ostacoli.")]
    [SerializeField] private float raggioCliente = 0.3f;

    [Tooltip("Zone da evitare se c'è un'altra strada: il cancello del giardino, così chi arriva entra dalla porta principale.")]
    [SerializeField] private Bounds[] passaggiSecondari;

    private const int AreaSecondaria = 3; // Primo tipo di area libero in Unity
    private const float CostoSecondario = 10f;

    private NavMeshDataInstance navMesh;
    private NavMeshData dati;

    private bool daRicostruire;

    private void Awake()
    {
        NavMesh.SetAreaCost(AreaSecondaria, CostoSecondario);
        Ricostruisci();
    }
    private void OnEnable() => GestoreSalvataggio.FineCaricamento += Prenota;
    private void OnDisable() => GestoreSalvataggio.FineCaricamento -= Prenota;
    private void OnDestroy() => navMesh.Remove();

    // Dopo un caricamento si aspetta un frame, così clienti e mobili tolti sono già spariti
    private void Prenota() => daRicostruire = true;

    private void Update()
    {
        if (!daRicostruire) return;
        daRicostruire = false;
        Ricostruisci();
    }

    public void Ricostruisci()
    {
        Bounds area = new Bounds(transform.position, dimensioneArea);
        List<NavMeshBuildSource> sorgenti = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(area, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders,
            0, new List<NavMeshBuildMarkup>(), sorgenti);

        // Ciò che si muove non deve lasciare buchi nel pavimento
        sorgenti.RemoveAll(s => SiMuove(s.component));

        foreach (Bounds b in passaggiSecondari ?? new Bounds[0])
        {
            sorgenti.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                transform = Matrix4x4.TRS(b.center, Quaternion.identity, Vector3.one),
                size = b.size,
                area = AreaSecondaria
            });
        }

        NavMeshBuildSettings impostazioni = NavMesh.GetSettingsByIndex(0);
        impostazioni.agentRadius = raggioCliente;
        impostazioni.agentHeight = 1.8f;
        impostazioni.agentClimb = 0.2f;

        if (dati == null)
        {
            dati = NavMeshBuilder.BuildNavMeshData(impostazioni, sorgenti, area, Vector3.zero, Quaternion.identity);
            navMesh = NavMesh.AddNavMeshData(dati);
        }
        else
        {
            // Aggiornare gli stessi dati, invece di sostituirli, non disturba chi sta camminando
            NavMeshBuilder.UpdateNavMeshData(dati, impostazioni, sorgenti, area);
        }
    }

    private static bool SiMuove(Component c)
    {
        if (c == null) return false;

        // Le ante si aprono da sole: il passaggio va considerato libero
        PortaLocale porta = c.GetComponentInParent<PortaLocale>();
        if (porta != null && porta.EUnAnta(c.transform)) return true;

        return c.GetComponentInParent<CharacterController>() != null
               || c.GetComponentInParent<OggettoRaccoglibile>() != null
               || c.GetComponentInParent<Cliente>() != null
               || c.GetComponentInParent<Dipendente>() != null
               || c.GetComponentInParent<Traffico>() != null; // Solo le auto in marcia, non quelle parcheggiate
    }
}
