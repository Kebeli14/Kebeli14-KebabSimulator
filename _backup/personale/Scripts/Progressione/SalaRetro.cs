using UnityEngine;

/// <summary>Seconda sala dietro la cucina: comprandola si apre un passaggio nel muro di fondo.</summary>
public class SalaRetro : Espansione
{
    [Tooltip("Spazio davanti al passaggio che deve essere libero da mobili.")]
    [SerializeField] private Bounds passaggio;

    public override string Nome => "Sala sul retro";
    public override string Descrizione => "Una seconda sala da 45 m², in fondo a destra";

    protected override string Impedimento()
    {
        foreach (Collider c in Physics.OverlapBox(passaggio.center, passaggio.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (c.GetComponentInParent<OggettoPiazzabile>() != null || c.GetComponentInParent<OggettoRaccoglibile>() != null)
            {
                return "Prima libera la parete in fondo a destra";
            }
        }
        return null;
    }

    protected override void ScriviStato(DatiSalvataggio dati, bool comprata) => dati.salaRetro = comprata;
    protected override bool LeggiStato(DatiSalvataggio dati) => dati.salaRetro;
}
