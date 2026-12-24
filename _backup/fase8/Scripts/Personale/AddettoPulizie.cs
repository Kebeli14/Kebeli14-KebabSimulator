using System.Collections;
using UnityEngine;

/// <summary>Sparecchia i tavoli, butta i rifiuti e toglie le macchie, partendo da ciò che ha più vicino.</summary>
public class AddettoPulizie : Dipendente
{
    [SerializeField, Min(0.1f)] private float secondiPerRifiuto = 1f;
    [SerializeField, Min(0.1f)] private float secondiPerMacchia = 2.5f;

    protected override IEnumerator Lavora()
    {
        while (true)
        {
            Component sporco = PiuVicino();
            if (sporco == null)
            {
                yield return Vai(Locale.PuntoRiposo);
                yield return new WaitForSeconds(1f);
                continue;
            }

            yield return VaiEGuarda(sporco.transform.position);
            yield return new WaitForSeconds(sporco is Macchia ? secondiPerMacchia : secondiPerRifiuto);

            // Nel frattempo può averci pensato il giocatore
            if (sporco == null) continue;
            if (sporco is Macchia macchia)
            {
                macchia.Pulisci(1f);
            }
            else if (sporco is OggettoRaccoglibile rifiuto && !rifiuto.InMano)
            {
                GestoreSuoni.Riproduci(Suono.Sacco, rifiuto.transform.position);
                rifiuto.Elimina();
            }
        }
    }

    private Component PiuVicino()
    {
        Component scelto = null;
        float migliore = float.MaxValue;

        foreach (OggettoRaccoglibile o in OggettoRaccoglibile.Tutti)
        {
            if (o.ERifiuto && !o.InMano && AreaArredabile.Contiene(o.transform.position)) Confronta(o, ref scelto, ref migliore);
        }
        foreach (Macchia m in GestoreSporco.Macchie) Confronta(m, ref scelto, ref migliore);
        return scelto;
    }

    private void Confronta(Component c, ref Component scelto, ref float migliore)
    {
        float d = (c.transform.position - transform.position).sqrMagnitude;
        if (d >= migliore) return;
        migliore = d;
        scelto = c;
    }
}
