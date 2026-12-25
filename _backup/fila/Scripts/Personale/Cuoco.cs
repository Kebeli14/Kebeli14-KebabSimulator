using System.Collections;
using UnityEngine;

/// <summary>
/// Prepara il kebab del primo cliente dopo che ha ordinato, usando le stesse scorte del giocatore,
/// e lo appoggia incartato sul bancone. Se cade lo raccoglie. Se manca qualcosa di indispensabile avvisa e aspetta.
/// </summary>
public class Cuoco : Dipendente
{
    [Tooltip("Secondi per ogni gesto: prendere, tagliare, condire, incartare.")]
    [SerializeField, Min(0.1f)] private float secondiPerGesto = 1.1f;

    private const float PausaAvvisi = 20f;
    private const float Pausa = 0.4f;
    private const float AttesaPrimaDiRimediare = 3f;

    // Piadina e kebab restano dritti anche se l'avambraccio è inclinato
    private static readonly Vector3 posizioneInMano = new Vector3(0f, -0.36f, 0.06f);
    private static readonly Quaternion rotazioneInMano = Quaternion.Euler(90f, 0f, 0f);

    private OggettoRaccoglibile inMano;
    private Cliente servito; // Ultimo cliente a cui ha già preparato il kebab
    private OggettoRaccoglibile pronto; // Il kebab preparato per lui
    private float fuoriPosto; // Secondi da cui quel kebab non è dove dovrebbe
    private float prossimoAvviso;

    protected override IEnumerator Lavora()
    {
        yield return VaiEGuarda(Locale.PuntoSulBancone(-0.6f, 0f));
        while (true)
        {
            Cliente cliente = Locale.Clienti.PrimoDellaFila;
            if (Aspetta(cliente))
            {
                if (cliente != servito) yield return Prepara(cliente);
                else yield return Rimedia();
            }
            yield return new WaitForSeconds(Pausa);
        }
    }

    private static bool Aspetta(Cliente cliente) => cliente != null && cliente.StatoAttuale == Cliente.Stato.AspettaKebab;

    private IEnumerator Prepara(Cliente cliente)
    {
        // 1. Piadina
        PilaPiadine pila = Magazzino.Trova<PilaPiadine>(p => p.Quantita > 0);
        if (pila == null)
        {
            Avvisa("mancano le piadine");
            yield break;
        }
        yield return VaiEGuarda(pila.transform.position);
        yield return new WaitForSeconds(secondiPerGesto);
        if (!Aspetta(cliente) || !pila.PrendiUna()) yield break;

        Prendi(Instantiate(pila.PrefabPiadina, transform.position, Quaternion.identity));
        Kebab kebab = inMano.GetComponent<Kebab>();
        GestoreSuoni.Riproduci(Suono.Piadina, transform.position);

        // 2. Ingredienti, nell'ordine in cui li ha chiesti
        foreach (Ingrediente i in cliente.Ordine.Richiesti)
        {
            if (i.usaCottura) yield return Taglia(cliente, kebab);
            else yield return Condisci(kebab, i);

            if (!Aspetta(cliente))
            {
                Butta();
                yield break;
            }
        }

        // 3. Carta
        RotoloCarta rotolo = null;
        while (rotolo == null || !rotolo.PrendiUna())
        {
            rotolo = Magazzino.Trova<RotoloCarta>(r => r.Quantita > 0);
            if (rotolo == null)
            {
                Avvisa("manca la carta");
                yield return new WaitForSeconds(1f);
            }
            else
            {
                yield return VaiEGuarda(rotolo.transform.position);
                yield return new WaitForSeconds(secondiPerGesto);
            }

            if (!Aspetta(cliente))
            {
                Butta();
                yield break;
            }
        }
        kebab.Incarta();

        yield return Appoggia();
        servito = cliente;
    }

    /// <summary>Lascia il kebab sdraiato sul bancone, nel primo posto libero.</summary>
    private IEnumerator Appoggia()
    {
        Vector3 posto;
        while (!Locale.PostoLiberoSulBancone(out posto)) yield return new WaitForSeconds(0.5f);
        yield return VaiEGuarda(posto);
        inMano.TornaLibero(posto, inMano.RotazioneDaPosato(Locale.Bancone.rotation));
        GestoreSuoni.Riproduci(Suono.Posa, posto);
        pronto = inMano;
        fuoriPosto = 0f;
        inMano = null;
        Animazione.ConKebab = false;
    }

    /// <summary>Se il kebab è caduto lo rimette sul bancone, se è sparito ne prepara un altro.</summary>
    private IEnumerator Rimedia()
    {
        bool sparito = pronto == null || !pronto.isActiveAndEnabled;
        if (!sparito && (pronto.InMano || Locale.SulBancone(pronto.transform.position)))
        {
            fuoriPosto = 0f;
            yield break;
        }

        fuoriPosto += Pausa;
        if (fuoriPosto < AttesaPrimaDiRimediare) yield break;
        fuoriPosto = 0f;

        if (sparito)
        {
            servito = null;
            yield break;
        }

        yield return VaiEGuarda(pronto.transform.position);
        if (pronto == null || pronto.InMano || !pronto.isActiveAndEnabled) yield break;
        Prendi(pronto);
        yield return Appoggia();
    }

    private void Prendi(OggettoRaccoglibile oggetto)
    {
        inMano = oggetto;
        inMano.CediA(Animazione.Mano, posizioneInMano, rotazioneInMano);
        Animazione.ConKebab = true;
    }

    protected override void PrimaDiUscire() => Butta();

    private IEnumerator Taglia(Cliente cliente, Kebab kebab)
    {
        while (Aspetta(cliente))
        {
            Girarrosto g = Magazzino.Trova<Girarrosto>(x => x.Quantita > 0);
            if (g == null)
            {
                Avvisa("la carne è finita");
                yield return new WaitForSeconds(1f);
                continue;
            }

            yield return VaiEGuarda(g.transform.position);
            if (!g.Acceso) g.Commuta();

            if (Cottura.EBruciata(g.CotturaAttuale))
            {
                g.ScartaStrato();
            }
            else if (!Cottura.ECruda(g.CotturaAttuale))
            {
                yield return new WaitForSeconds(secondiPerGesto);
                if (g.Taglia(kebab)) yield break;
            }
            yield return new WaitForSeconds(0.5f); // Aspetta che cuocia
        }
    }

    private IEnumerator Condisci(Kebab kebab, Ingrediente ingrediente)
    {
        DistributoreIngrediente d = Magazzino.Trova<DistributoreIngrediente>(x => x.Ingrediente == ingrediente && x.Quantita > 0);
        if (d == null)
        {
            Avvisa("manca " + ingrediente.nome.ToLower() + ", vado avanti senza");
            yield break;
        }

        yield return VaiEGuarda(d.transform.position);
        yield return new WaitForSeconds(secondiPerGesto);
        if (d.PrendiUna()) kebab.Aggiungi(ingrediente);
    }

    private void Butta()
    {
        if (inMano != null) Destroy(inMano.gameObject);
        inMano = null;
        Animazione.ConKebab = false;
    }

    private void Avvisa(string cosa)
    {
        if (Time.time < prossimoAvviso) return;
        prossimoAvviso = Time.time + PausaAvvisi;
        Notifiche.MostraErrore("Cuoco: " + cosa);
    }
}
