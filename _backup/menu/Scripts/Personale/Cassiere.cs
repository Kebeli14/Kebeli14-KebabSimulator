using System.Collections;
using UnityEngine;

/// <summary>
/// Sta al bancone: prende gli ordini e consegna i kebab incartati che trova appoggiati sul piano,
/// scegliendo quello giusto per il cliente.
/// </summary>
public class Cassiere : Dipendente
{
    [SerializeField] private float secondiPerOrdine = 1.2f;
    [SerializeField] private float secondiPerConsegna = 0.8f;

    [Tooltip("Sotto questo punteggio il kebab non è quello ordinato: non lo consegna.")]
    [SerializeField, Range(0f, 1f)] private float punteggioMinimo = 0.7f;

    private const float SpostamentoLaterale = 0.45f; // Non proprio davanti al cliente, per lasciar passare il cuoco

    protected override IEnumerator Lavora()
    {
        while (true)
        {
            Vector3 posto = Locale.PuntoSulBancone(SpostamentoLaterale, 0f);
            yield return VaiEGuarda(posto);

            // Resta fermo finché il bancone non viene spostato
            Vector3 bancone = Locale.Bancone.position;
            while (bancone == Locale.Bancone.position)
            {
                yield return Servi(Locale.Clienti.PrimoDellaFila);
                yield return new WaitForSeconds(0.3f);
            }
        }
    }

    private IEnumerator Servi(Cliente cliente)
    {
        if (cliente == null) yield break;

        if (cliente.StatoAttuale == Cliente.Stato.VuoleOrdinare)
        {
            yield return Guarda(cliente.transform.position);
            yield return new WaitForSeconds(secondiPerOrdine);
            if (cliente != null) cliente.PrendiOrdine();
        }
        else if (cliente.StatoAttuale == Cliente.Stato.AspettaKebab)
        {
            if (CercaKebab(cliente) == null) yield break;
            yield return Guarda(cliente.transform.position);
            yield return new WaitForSeconds(secondiPerConsegna);

            // Intanto il giocatore può averlo preso, o il cliente essersene andato
            if (cliente == null || cliente.StatoAttuale != Cliente.Stato.AspettaKebab) yield break;
            OggettoRaccoglibile kebab = CercaKebab(cliente);
            if (kebab != null) cliente.Ricevi(kebab);
        }
    }

    private OggettoRaccoglibile CercaKebab(Cliente cliente)
    {
        OggettoRaccoglibile scelto = null;
        float migliore = punteggioMinimo;
        foreach (OggettoRaccoglibile o in OggettoRaccoglibile.Tutti)
        {
            if (o.InMano || !o.TryGetComponent(out Kebab k) || !k.Incartato || !Locale.SulBancone(o.transform.position)) continue;
            float voto = cliente.Ordine.Valuta(k.Ingredienti, k.CotturaCarne, 1f).punteggio;
            if (voto < migliore) continue;
            migliore = voto;
            scelto = o;
        }
        return scelto;
    }
}
