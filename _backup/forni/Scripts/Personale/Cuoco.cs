using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prepara tutto ciò che ha ordinato il primo cliente, usando le stesse scorte del giocatore, e lo
/// lascia sul bancone. Nei momenti liberi riempie le postazioni con le scatole che trova e tiene
/// d'occhio lo spiedo. A fine giornata spegne i girarrosti prima di andare a casa.
/// </summary>
public class Cuoco : Dipendente
{
    [Tooltip("Secondi per ogni gesto: prendere, tagliare, condire, incartare.")]
    [SerializeField, Min(0.1f)] private float secondiPerGesto = 1.1f;

    private const float PausaAvvisi = 20f;
    private const float Pausa = 0.4f;
    private const float AttesaPrimaDiRimediare = 3f;
    private const float CotturaPerSpegnere = 1.15f; // Ben cotta e ancora lontana dal bruciare
    private const float DistanzaKebab = 0.36f;

    // Ciò che porta resta dritto anche se l'avambraccio è inclinato
    private static readonly Quaternion rotazioneInMano = Quaternion.Euler(90f, 0f, 0f);

    // Scatola tenuta a due mani, rispetto ai piedi
    private static readonly Vector3 postoScatola = new Vector3(0f, 1.05f, 0.42f);
    private const float PresaScatola = 0.25f;

    private OggettoRaccoglibile inMano;
    private OggettoRaccoglibile scatola;
    private Transform presaDestra;
    private Transform presaSinistra;

    private Cliente servito; // Ultimo cliente a cui ha già preparato il kebab
    private OggettoRaccoglibile pronto; // Il kebab preparato per lui
    private float fuoriPosto; // Secondi da cui quel kebab non è dove dovrebbe
    private float prossimoAvviso;
    private bool occupato; // Vero se nell'ultimo giro ha trovato qualcosa da fare

    protected override IEnumerator Lavora()
    {
        yield return VaiEGuarda(Locale.PuntoSulBancone(-0.6f, 0f));
        while (true)
        {
            occupato = false;
            Cliente cliente = Locale.Clienti.PrimoDellaFila;
            if (Aspetta(cliente)) yield return Servi(cliente);
            if (!occupato) yield return TempoLibero(Aspetta(cliente));
            if (!occupato) yield return new WaitForSeconds(Pausa);
        }
    }

    private static bool Aspetta(Cliente cliente) => cliente != null && cliente.StatoAttuale == Cliente.Stato.AspettaKebab;

    // ---------- Ordine ----------

    /// <summary>Fa una cosa sola per volta: prima ciò che deve cuocere, così nel frattempo prepara il resto.</summary>
    private IEnumerator Servi(Cliente cliente)
    {
        List<Piatto> mancano = new List<Piatto>();
        foreach (Piatto p in cliente.Ordine.DaRicevere)
        {
            if (!p.EKebab && !Locale.GiaPronto(p)) mancano.Add(p);
        }

        foreach (Piatto p in mancano)
        {
            if (!p.InForno || CercaInForno(p, out _) != null) continue;
            yield return Inforna(cliente, p);
            if (occupato) yield break;
        }

        if (cliente == null || !Aspetta(cliente)) yield break;
        if (cliente.Ordine.KebabAtteso != null)
        {
            if (cliente != servito)
            {
                yield return PreparaKebab(cliente);
                if (occupato) yield break;
            }
            else
            {
                yield return Rimedia();
                if (occupato) yield break;
            }
        }

        foreach (Piatto p in mancano)
        {
            if (p.InForno) continue;
            yield return PrendiPietanza(p);
            if (inMano == null) continue;
            yield return Appoggia();
            yield break;
        }

        foreach (Piatto p in mancano)
        {
            Pietanza cotta = p.InForno ? CercaInForno(p, out _) : null;
            if (cotta == null || cotta.Livello < Cottura.Ideale) continue;
            yield return Sforna(p);
            yield break;
        }
    }

    // ---------- Kebab ----------

    private IEnumerator PreparaKebab(Cliente cliente)
    {
        // 1. Piadina
        PilaPiadine pila = null;
        yield return TrovaPiena<PilaPiadine>(p => true, trovata => pila = trovata);
        if (pila == null)
        {
            Avvisa("mancano le piadine");
            yield break;
        }
        occupato = true;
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
            rotolo = null;
            yield return TrovaPiena<RotoloCarta>(r => true, trovato => rotolo = trovato);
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

        pronto = inMano;
        yield return Appoggia();
        servito = cliente;
        Locale.Assegna(pronto, cliente);
    }

    private IEnumerator Taglia(Cliente cliente, Kebab kebab)
    {
        while (Aspetta(cliente))
        {
            Girarrosto g = null;
            yield return TrovaPiena<Girarrosto>(x => true, trovato => g = trovato);
            if (g == null)
            {
                Avvisa("la carne è finita");
                yield return new WaitForSeconds(1f);
                continue;
            }

            yield return VaiEGuarda(g.transform.position);
            if (Cottura.EBruciata(g.CotturaAttuale)) g.ScartaStrato();
            if (!Cottura.ECruda(g.CotturaAttuale))
            {
                yield return new WaitForSeconds(secondiPerGesto);
                if (g.Taglia(kebab)) yield break;
            }
            if (!g.Acceso) g.Commuta();
            yield return new WaitForSeconds(0.5f); // Aspetta che cuocia
        }
    }

    private IEnumerator Condisci(Kebab kebab, Ingrediente ingrediente)
    {
        DistributoreIngrediente d = null;
        yield return TrovaPiena<DistributoreIngrediente>(x => x.Ingrediente == ingrediente, trovato => d = trovato);
        if (d == null)
        {
            Avvisa("manca " + ingrediente.nome.ToLower() + ", vado avanti senza");
            yield break;
        }

        yield return VaiEGuarda(d.transform.position);
        yield return new WaitForSeconds(secondiPerGesto);
        if (d.PrendiUna()) kebab.Aggiungi(ingrediente);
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
        occupato = true;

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

    // ---------- Bibite e forno ----------

    /// <summary>Alla fine ha il pezzo in mano, oppure niente se è finito.</summary>
    private IEnumerator PrendiPietanza(Piatto piatto)
    {
        DistributorePietanza d = null;
        yield return TrovaPiena<DistributorePietanza>(x => x.Piatto == piatto, trovato => d = trovato);
        if (d == null) yield break;

        occupato = true;
        yield return VaiAccanto(d.transform.position, 0.85f);
        yield return new WaitForSeconds(secondiPerGesto * 0.7f);
        if (d != null && d.PrendiUna()) Prendi(d.Crea());
    }

    private static Pietanza CercaInForno(Piatto piatto, out Forno forno)
    {
        foreach (Forno f in Forno.Tutti)
        {
            Pietanza p = f.Cerca(piatto);
            if (p == null) continue;
            forno = f;
            return p;
        }
        forno = null;
        return null;
    }

    /// <summary>Preferisce il forno a legna, che cuoce prima e meglio.</summary>
    private static Forno FornoLibero()
    {
        Forno scelto = null;
        foreach (Forno f in Forno.Tutti)
        {
            if (f.Libero && (scelto == null || f.ALegna)) scelto = f;
        }
        return scelto;
    }

    private IEnumerator Inforna(Cliente cliente, Piatto piatto)
    {
        if (FornoLibero() == null)
        {
            // Magari i posti sono occupati da qualcosa di bruciato, oppure manca solo la legna
            foreach (Forno f in Forno.Tutti)
            {
                if (f.PrimaBruciata() != null)
                {
                    yield return SvuotaBruciato(f);
                    yield break;
                }
                if (!f.ALegna || f.Quantita > 0) continue;
                yield return Rifornisci(f);
                if (occupato) yield break;
            }
            Avvisa("nessun forno libero");
            yield break;
        }

        yield return PrendiPietanza(piatto);
        if (inMano == null) yield break;

        Forno forno = FornoLibero();
        if (forno != null)
        {
            yield return VaiAccanto(forno.transform.position, 1.05f);
            yield return new WaitForSeconds(secondiPerGesto * 0.7f);
        }
        if (forno == null || !forno.Libero || inMano == null)
        {
            Butta();
            yield break;
        }

        Pietanza p = inMano.GetComponent<Pietanza>();
        LasciaMano();
        forno.Inforna(p);
    }

    private IEnumerator Sforna(Piatto piatto)
    {
        occupato = true;
        CercaInForno(piatto, out Forno forno);
        yield return VaiAccanto(forno.transform.position, 1.05f);
        yield return new WaitForSeconds(secondiPerGesto * 0.7f);

        Pietanza p = forno != null ? forno.Cerca(piatto) : null; // Intanto può averla presa il giocatore
        if (p == null || !p.Pronta) yield break;
        forno.Sforna(p);
        Prendi(p.Oggetto);
        yield return Appoggia();
    }

    private IEnumerator SvuotaBruciato(Forno forno)
    {
        occupato = true;
        yield return VaiAccanto(forno.transform.position, 1.05f);
        yield return new WaitForSeconds(secondiPerGesto);
        Pietanza p = forno != null ? forno.PrimaBruciata() : null;
        if (p == null) yield break;
        forno.Sforna(p);
        Destroy(p.gameObject);
        GestoreSuoni.Riproduci(Suono.Cestino, transform.position);
    }

    // ---------- Rifornimento ----------

    /// <summary>Cerca una postazione con scorta. Se sono vuote ma c'è una scatola adatta, prima la riempie.</summary>
    private IEnumerator TrovaPiena<T>(Predicate<T> adatta, Action<T> trovata) where T : class, IRifornibile
    {
        T piena = Magazzino.Trova<T>(x => x.Quantita > 0 && adatta(x));
        if (piena == null)
        {
            T vuota = Magazzino.Trova<T>(x => adatta(x) && CercaScatola(x) != null);
            if (vuota != null)
            {
                OggettoRaccoglibile sospeso = inMano; // Tiene la piadina con sé
                yield return Rifornisci(vuota);
                if (sospeso != null) Animazione.ConKebab = true;
                if (vuota.Quantita > 0) piena = vuota;
            }
        }
        trovata(piena);
    }

    private static Scatola CercaScatola(IRifornibile dove)
    {
        return Magazzino.Trova<Scatola>(s => !s.Vuota && dove.PuoRicevere(s) && !s.GetComponent<OggettoRaccoglibile>().InMano);
    }

    /// <summary>Porta una scatola alla postazione. Se avanza qualcosa la rimette dov'era, se è vuota la butta.</summary>
    private IEnumerator Rifornisci(IRifornibile dove)
    {
        Scatola s = CercaScatola(dove);
        if (s == null) yield break;
        occupato = true;

        Transform t = s.transform;
        yield return VaiAccanto(t.position, 0.75f);
        yield return new WaitForSeconds(secondiPerGesto * 0.6f);
        if (s == null || s.Vuota || !s.isActiveAndEnabled || s.GetComponent<OggettoRaccoglibile>().InMano) yield break;

        Vector3 origine = t.position;
        Quaternion giro = t.rotation;
        if (inMano != null) inMano.gameObject.SetActive(false); // Con la scatola servono due mani
        PrendiScatola(s.GetComponent<OggettoRaccoglibile>());

        Component postazione = (Component)dove;
        if (dove is Forno || dove is DistributorePietanza) yield return VaiAccanto(postazione.transform.position, 1.05f);
        else yield return VaiEGuarda(postazione.transform.position);
        yield return new WaitForSeconds(secondiPerGesto);
        if (postazione != null && dove.PuoRicevere(s)) dove.Rifornisci(s);

        if (s.Vuota)
        {
            OggettoRaccoglibile vuota = scatola;
            LasciaScatola();
            vuota.Elimina();
            GestoreSuoni.Riproduci(Suono.Cestino, transform.position);
        }
        else
        {
            yield return VaiAccanto(origine, 0.75f);
            PosaScatola(origine, giro);
        }
        if (inMano != null) inMano.gameObject.SetActive(true);
    }

    private void PrendiScatola(OggettoRaccoglibile oggetto)
    {
        if (presaDestra == null)
        {
            presaDestra = CreaPresa(PresaScatola);
            presaSinistra = CreaPresa(-PresaScatola);
        }
        scatola = oggetto;
        scatola.CediA(transform, postoScatola, Quaternion.identity);
        Animazione.ConKebab = false;
        Animazione.PresaDestra = presaDestra;
        Animazione.PresaSinistra = presaSinistra;
        GestoreSuoni.Riproduci(Suono.Scatola, transform.position);
    }

    private Transform CreaPresa(float x)
    {
        Transform t = new GameObject("Presa scatola").transform;
        t.SetParent(transform, false);
        t.localPosition = postoScatola + new Vector3(x, -0.06f, -0.04f);
        return t;
    }

    private void PosaScatola(Vector3 posizione, Quaternion giro)
    {
        // Se nel frattempo il posto è stato occupato, la lascia ai suoi piedi
        if (Physics.CheckBox(posizione, new Vector3(0.22f, 0.14f, 0.17f), giro, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            posizione = transform.position + transform.forward * 0.55f + Vector3.up * 0.2f;
            giro = transform.rotation;
        }
        OggettoRaccoglibile posata = scatola;
        LasciaScatola();
        posata.TornaLibero(posizione, giro, false);
        GestoreSuoni.Riproduci(Suono.Scatola, posizione);
    }

    private void LasciaScatola()
    {
        scatola = null;
        Animazione.PresaDestra = null;
        Animazione.PresaSinistra = null;
    }

    // ---------- Tempo libero e chiusura ----------

    private IEnumerator TempoLibero(bool clienteInAttesa)
    {
        // Lo spiedo: cuoce uno strato in anticipo e poi lo spegne, così non brucia
        foreach (Girarrosto g in Girarrosto.Tutti)
        {
            if (g.Quantita == 0) continue;
            bool daSpegnere = g.Acceso && g.CotturaAttuale >= CotturaPerSpegnere;
            bool daAccendere = !g.Acceso && Cottura.ECruda(g.CotturaAttuale);
            if (!daSpegnere && !daAccendere) continue;

            occupato = true;
            yield return VaiEGuarda(g.transform.position);
            if (g != null && g.Acceso == daSpegnere) g.Commuta();
            yield break;
        }
        if (clienteInAttesa) yield break;

        foreach (Forno f in Forno.Tutti)
        {
            if (f.PrimaBruciata() == null) continue;
            yield return SvuotaBruciato(f);
            yield break;
        }

        IRifornibile scarsa = Magazzino.Trova<IRifornibile>(x => x.ScortaBassa && CercaScatola(x) != null);
        if (scarsa != null) yield return Rifornisci(scarsa);
    }

    protected override IEnumerator UltimiLavori()
    {
        foreach (Girarrosto g in new List<Girarrosto>(Girarrosto.Tutti))
        {
            if (g == null || !g.Acceso) continue;
            yield return VaiEGuarda(g.transform.position);
            yield return new WaitForSeconds(0.4f);
            if (g != null && g.Acceso) g.Commuta();
        }
    }

    // ---------- Mani ----------

    private void Prendi(OggettoRaccoglibile oggetto)
    {
        inMano = oggetto;
        float distanza = oggetto.TryGetComponent(out Pietanza p) ? p.DistanzaMano : DistanzaKebab;
        inMano.CediA(Animazione.Mano, new Vector3(0f, -distanza, 0.06f), rotazioneInMano);
        Animazione.ConKebab = true;
    }

    /// <summary>Lascia ciò che ha in mano sul bancone, nel primo posto libero.</summary>
    private IEnumerator Appoggia()
    {
        occupato = true;
        Vector3 posto;
        while (!Locale.PostoLiberoSulBancone(inMano, out posto)) yield return new WaitForSeconds(0.5f);
        yield return VaiEGuarda(posto);
        inMano.TornaLibero(posto, inMano.RotazioneDaPosato(Locale.Bancone.rotation));
        GestoreSuoni.Riproduci(Suono.Posa, posto);
        fuoriPosto = 0f;
        LasciaMano();
    }

    private void LasciaMano()
    {
        inMano = null;
        Animazione.ConKebab = false;
    }

    private void Butta()
    {
        if (inMano != null) Destroy(inMano.gameObject);
        LasciaMano();
    }

    protected override void PrimaDiUscire()
    {
        if (scatola != null) PosaScatola(transform.position + transform.forward * 0.55f + Vector3.up * 0.2f, transform.rotation);
        Butta();
    }

    private void Avvisa(string cosa)
    {
        if (Time.time < prossimoAvviso) return;
        prossimoAvviso = Time.time + PausaAvvisi;
        Notifiche.MostraErrore("Cuoco: " + cosa);
    }
}
