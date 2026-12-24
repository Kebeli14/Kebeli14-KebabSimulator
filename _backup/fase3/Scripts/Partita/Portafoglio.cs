using UnityEngine;

/// <summary>Soldi del giocatore, in centesimi.</summary>
public class Portafoglio : MonoBehaviour, ISalvabile
{
    [SerializeField, Min(0)] private int centesimiIniziali;

    public int Centesimi { get; private set; }

    private void Awake() => Centesimi = centesimiIniziali;
    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    public void Incassa(int centesimi) => Centesimi += Mathf.Max(0, centesimi);

    /// <summary>Paga se i soldi bastano, altrimenti non toglie nulla e restituisce false.</summary>
    public bool Spendi(int centesimi)
    {
        if (centesimi < 0 || centesimi > Centesimi) return false;
        Centesimi -= centesimi;
        return true;
    }

    public void Salva(DatiSalvataggio dati) => dati.centesimi = Centesimi;
    public void Carica(DatiSalvataggio dati) => Centesimi = dati.centesimi;
}
