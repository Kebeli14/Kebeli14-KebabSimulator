using UnityEngine;

/// <summary>
/// Pezzetti di cibo che volano da un punto a un altro: fettine che cadono nel piatto, insalata
/// lanciata sulla piadina. È solo un effetto, si elimina da solo.
/// </summary>
public class PezziInVolo : MonoBehaviour
{
    private const float Ritardo = 0.05f; // Tra un pezzo e il successivo

    private static readonly int ProprietaColore = Shader.PropertyToID("_BaseColor");

    private Transform[] pezzi;
    private Vector3[] partenze;
    private Vector3[] arrivi;
    private Vector3[] giri;
    private float durata;
    private float arco;
    private float tempo;

    /// <summary>colore vale solo per la carne: per gli altri ingredienti è null.</summary>
    public static void Lancia(Ingrediente ingrediente, Color? colore, Vector3 da, Vector3 a, int quanti, float durata = 0.35f, float arco = 0.15f, float sparsi = 0.07f)
    {
        // Le salse sono una forma sola, che non ha senso far volare
        if (ingrediente == null || ingrediente.mesh == null || ingrediente.pezzi == 1) return;

        PezziInVolo volo = new GameObject("Pezzi in volo").AddComponent<PezziInVolo>();
        volo.durata = durata;
        volo.arco = arco;
        volo.pezzi = new Transform[quanti];
        volo.partenze = new Vector3[quanti];
        volo.arrivi = new Vector3[quanti];
        volo.giri = new Vector3[quanti];

        for (int i = 0; i < quanti; i++)
        {
            GameObject go = new GameObject(ingrediente.nome);
            Transform t = go.transform;
            t.SetParent(volo.transform, false);
            t.localScale = ingrediente.dimensionePezzo;
            t.rotation = Random.rotation;
            volo.pezzi[i] = t;
            volo.partenze[i] = da + Random.insideUnitSphere * 0.02f;
            volo.arrivi[i] = a + new Vector3(Random.Range(-sparsi, sparsi), 0f, Random.Range(-sparsi, sparsi));
            volo.giri[i] = Random.insideUnitSphere * 500f;
            t.position = volo.partenze[i];
            go.SetActive(false);

            go.AddComponent<MeshFilter>().sharedMesh = ingrediente.mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            if (ingrediente.materiali != null && ingrediente.materiali.Length > 0) r.sharedMaterials = ingrediente.materiali;
            else r.sharedMaterial = ingrediente.materiale;
            if (!colore.HasValue) continue;
            MaterialPropertyBlock blocco = new MaterialPropertyBlock();
            blocco.SetColor(ProprietaColore, colore.Value);
            r.SetPropertyBlock(blocco);
        }
    }

    private void Update()
    {
        tempo += Time.deltaTime;
        bool finito = true;
        for (int i = 0; i < pezzi.Length; i++)
        {
            float t = (tempo - i * Ritardo) / durata;
            if (t < 1f) finito = false;
            bool visibile = t > 0f && t < 1f;
            if (pezzi[i].gameObject.activeSelf != visibile) pezzi[i].gameObject.SetActive(visibile);
            if (!visibile) continue;
            pezzi[i].position = Vector3.Lerp(partenze[i], arrivi[i], t) + Vector3.up * (arco * 4f * t * (1f - t));
            pezzi[i].Rotate(giri[i] * Time.deltaTime);
        }
        if (finito) Destroy(gameObject);
    }
}
