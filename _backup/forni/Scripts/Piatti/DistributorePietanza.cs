using UnityEngine;

/// <summary>Frigo delle bibite o scomparto del congelatore: a mani vuote si prende un pezzo.</summary>
public class DistributorePietanza : Postazione, IUsaIdArredo
{
    [Header("Pietanza")]
    [SerializeField] private Piatto piatto;

    public Piatto Piatto => piatto;

    // Nello stesso mobile possono essercene due: il codice del piatto li distingue
    public void ImpostaId(string idMobile) => AssegnaId(idMobile + "_" + piatto.codice);

    protected override string Azione(Interazione giocatore) => giocatore.HaOggettoInMano ? null : "Prendi " + piatto.nome.ToLower();

    protected override void Esegui(Interazione giocatore) => giocatore.Prendi(Crea());

    /// <summary>Crea il pezzo senza toccare la scorta.</summary>
    public OggettoRaccoglibile Crea()
    {
        OggettoRaccoglibile nuovo = Instantiate(piatto.prefab, transform.position + Vector3.up, Quaternion.identity);
        nuovo.name = piatto.prefab.name;
        return nuovo;
    }
}
