using System.Collections.Generic;
using UnityEngine;

/// <summary>Fa passare ogni tanto un'auto in una delle due corsie.</summary>
public class Traffico : MonoBehaviour
{
    [SerializeField] private Automobile prefab;
    [SerializeField] private Transform giocatore;

    [Tooltip("Inizio di ogni corsia: la freccia blu indica il senso di marcia.")]
    [SerializeField] private Transform[] corsie;
    [SerializeField] private float lunghezza = 72f;

    [Header("Ritmo")]
    [SerializeField, Min(0)] private int autoMassime = 4;
    [SerializeField] private float pausaMinima = 5f;
    [SerializeField] private float pausaMassima = 14f;
    [SerializeField] private float velocitaMinima = 7f;
    [SerializeField] private float velocitaMassima = 10f;

    private readonly List<Automobile> inStrada = new List<Automobile>();
    private float prossima = 2f;

    public Transform Giocatore => giocatore;

    private void Update()
    {
        prossima -= Time.deltaTime;
        if (prossima > 0f || inStrada.Count >= autoMassime) return;
        prossima = Random.Range(pausaMinima, pausaMassima);

        Transform corsia = corsie[Random.Range(0, corsie.Length)];
        if (inStrada.Exists(a => (a.transform.position - corsia.position).sqrMagnitude < 144f)) return; // Partenza occupata

        Automobile nuova = Instantiate(prefab, corsia.position, corsia.rotation);
        nuova.name = prefab.name;
        nuova.transform.SetParent(transform, true);
        nuova.Parti(this, Random.Range(velocitaMinima, velocitaMassima), lunghezza);
        inStrada.Add(nuova);
    }

    public bool AutoDavanti(Automobile chi, float distanza)
    {
        return inStrada.Exists(a => a != chi && chi.Davanti(a.transform.position, distanza));
    }

    public void Togli(Automobile automobile)
    {
        inStrada.Remove(automobile);
        Destroy(automobile.gameObject);
    }
}
