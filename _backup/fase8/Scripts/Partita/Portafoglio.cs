using UnityEngine;

/// <summary>Soldi del giocatore, in centesimi. Il fido permette di andare un po' in rosso.</summary>
public class Portafoglio : MonoBehaviour, ISalvabile
{
    [SerializeField, Min(0)] private int centesimiIniziali = 5000;

    [Tooltip("Quanto si può andare sotto zero, così non si resta mai bloccati senza merce.")]
    [SerializeField, Min(0)] private int fido = 5000;

    private int speseDaRiepilogare;

    public int Centesimi { get; private set; }
    public int Fido => fido;

    private void Awake() => Centesimi = centesimiIniziali;
    private void OnEnable() => GestoreSalvataggio.Registra(this);
    private void OnDisable() => GestoreSalvataggio.Rimuovi(this);

    public void Incassa(int centesimi) => Centesimi += Mathf.Max(0, centesimi);

    public bool PuoSpendere(int centesimi) => centesimi >= 0 && Centesimi - centesimi >= -fido;

    /// <summary>Paga se soldi e fido bastano, altrimenti non toglie nulla e restituisce false.</summary>
    public bool Spendi(int centesimi)
    {
        if (!PuoSpendere(centesimi)) return false;
        Centesimi -= centesimi;
        speseDaRiepilogare += centesimi;
        return true;
    }

    /// <summary>Toglie i soldi in ogni caso, anche oltre il fido: gli stipendi vanno pagati.</summary>
    public void Addebita(int centesimi)
    {
        Centesimi -= centesimi;
        speseDaRiepilogare += centesimi;
    }

    /// <summary>Spese fatte dall'ultima chiusura, comprese quelle a locale chiuso. Poi riparte da zero.</summary>
    public int RitiraSpese()
    {
        int spese = speseDaRiepilogare;
        speseDaRiepilogare = 0;
        return spese;
    }

    public void Salva(DatiSalvataggio dati)
    {
        dati.centesimi = Centesimi;
        dati.speseDaRiepilogare = speseDaRiepilogare;
    }

    public void Carica(DatiSalvataggio dati)
    {
        Centesimi = dati.centesimi;
        speseDaRiepilogare = dati.speseDaRiepilogare;
    }
}
