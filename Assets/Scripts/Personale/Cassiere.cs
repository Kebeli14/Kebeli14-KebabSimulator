using System.Collections;
using UnityEngine;

/// <summary>
/// Sta al bancone: prende gli ordini e consegna ciò che trova appoggiato sul piano, scegliendo
/// quello che il cliente ha chiesto.
/// </summary>
public class Cassiere : Dipendente
{
    [SerializeField] private float secondiPerOrdine = 1.2f;
    [SerializeField] private float secondiPerConsegna = 0.8f;

    [Tooltip("Sotto questo punteggio il kebab non è quello ordinato: non lo consegna.")]
    [SerializeField, Range(0f, 1f)] private float punteggioMinimo = 0.7f;

    private const float SpostamentoLaterale = 1.2f; // In fondo al bancone, così il cuoco ha spazio per lavorare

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

                // Senza nessuno da servire porta dentro le consegne
                Scatola consegna = Locale.Clienti.FilaVuota ? Locale.ScatolaDaPortare(this) : null;
                if (consegna != null)
                {
                    yield return PortaDentro(consegna);
                    break; // Torna al suo posto
                }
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
            if (Cerca(cliente) == null) yield break;
            yield return Guarda(cliente.transform.position);
            yield return new WaitForSeconds(secondiPerConsegna);

            // Intanto il giocatore può averlo preso, o il cliente essersene andato
            if (cliente == null || cliente.StatoAttuale != Cliente.Stato.AspettaKebab) yield break;
            OggettoRaccoglibile trovato = Cerca(cliente);
            if (trovato != null) cliente.Ricevi(trovato);
        }
    }

    /// <summary>Qualcosa sul bancone che il cliente sta aspettando. Tra i kebab sceglie il più giusto.</summary>
    private OggettoRaccoglibile Cerca(Cliente cliente)
    {
        OggettoRaccoglibile scelto = null;
        float migliore = 0f;
        foreach (OggettoRaccoglibile o in OggettoRaccoglibile.Tutti)
        {
            if (o.InMano || !cliente.PuoRicevere(o) || !Locale.SulBancone(o.transform.position)) continue;

            float voto;
            if (o.TryGetComponent(out Kebab k))
            {
                Valutazione v = cliente.Ordine.Valuta(k.Ingredienti, k.CotturaCarne);
                if (v.rifiutato || (v.punteggio < punteggioMinimo && !Locale.EPer(o, cliente))) continue;
                voto = v.punteggio;
            }
            else
            {
                Pietanza p = o.GetComponent<Pietanza>();
                if (p.Bruciata) continue;
                voto = p.Voto;
            }
            if (voto <= migliore) continue;
            migliore = voto;
            scelto = o;
        }
        return scelto;
    }
}
