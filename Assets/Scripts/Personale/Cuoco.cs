using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prepara tutto ciò che ha ordinato il primo cliente, usando le stesse scorte del giocatore, e lo
/// lascia sul bancone. Il kebab lo compone sul bancone: taglia la carne nel suo piatto di metallo e
/// la versa sulla piadina. Nei momenti liberi riempie le postazioni con le scatole.
/// Il girarrosto lo spegne solo alla chiusura, prima di andare a casa.
/// </summary>
public class Cuoco : Dipendente
{
    [Tooltip("Secondi per ogni gesto: prendere, tagliare, condire, incartare.")]
    [SerializeField, Min(0.1f)] private float secondiPerGesto = 1.1f;

    private const float PausaAvvisi = 20f;
    private const float Pausa = 0.4f;
    private const float AttesaPrimaDiRimediare = 3f;
    private const int ScortaNelPiatto = 3; // Porzioni tagliate in anticipo
    private const float DistanzaKebab = 0.36f;

    // Ciò che porta resta dritto anche se l'avambraccio è inclinato
    private static readonly Quaternion rotazioneInMano = Quaternion.Euler(90f, 0f, 0f);

    private enum Gesto { Niente, PortaPiatto, Taglia, Versa }

    [Tooltip("Secondi per tagliare una porzione.")]
    [SerializeField, Min(0.1f)] private float secondiPerTaglio = 1.6f;

    private static readonly Vector3 piattoInMano = new Vector3(-0.1f, 1.04f, 0.42f);

    private OggettoRaccoglibile inMano;
    private Kebab piadina;      // Quella aperta sul bancone
    private Transform piano;    // Segue il bancone: ci si appoggia ciò che il giocatore non può prendere
    private PiattoCarne piatto;
    private AttrezzoInMano affettatrice;
    private Transform presaPiatto;
    private Girarrosto spiedo;  // Quello che sta tagliando
    private Gesto gesto;
    private float tempoGesto;
    private float prossimaFettina;

    private Cliente servito; // Ultimo cliente a cui ha già preparato il kebab
    private OggettoRaccoglibile pronto; // Il kebab preparato per lui
    private float fuoriPosto; // Secondi da cui quel kebab non è dove dovrebbe
    private float prossimoAvviso;
    private bool occupato; // Vero se nell'ultimo giro ha trovato qualcosa da fare

    protected override IEnumerator Lavora()
    {
        PreparaAttrezzi();
        yield return VaiEGuarda(PuntoPreparazione);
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

    /// <summary>
    /// Appoggia la piadina sul bancone, ci versa la carne dal piatto, la condisce e la incarta.
    /// Se nel piatto la carne non basta va prima a tagliarla.
    /// </summary>
    private IEnumerator PreparaKebab(Cliente cliente)
    {
        // 1. Piadina, aperta sul bancone
        PilaPiadine pila = null;
        yield return TrovaPiena<PilaPiadine>(p => true, trovata => pila = trovata);
        if (pila == null)
        {
            Avvisa("mancano le piadine");
            yield break;
        }
        occupato = true;
        yield return VaiEGuarda(pila.transform.position);
        yield return new WaitForSeconds(secondiPerGesto * 0.6f);
        if (!Aspetta(cliente) || !pila.PrendiUna()) yield break;

        Prendi(Instantiate(pila.PrefabPiadina, transform.position, Quaternion.identity));
        GestoreSuoni.Riproduci(Suono.Piadina, transform.position);
        yield return VaiEGuarda(PuntoPreparazione);
        yield return new WaitForSeconds(secondiPerGesto * 0.4f);
        piadina = inMano.GetComponent<Kebab>();
        inMano.CediA(piano, new Vector3(PostoPiadina.x, 0.027f, PostoPiadina.y), Quaternion.identity);
        LasciaMano();
        GestoreSuoni.Riproduci(Suono.Posa, piadina.transform.position);

        // 2. Carne: dallo spiedo al piatto, dal piatto alla piadina
        int porzioni = 0;
        foreach (Ingrediente i in cliente.Ordine.Richiesti) if (i.usaCottura) porzioni++;
        yield return TagliaNelPiatto(porzioni, () => Aspetta(cliente));
        if (!Aspetta(cliente))
        {
            ButtaPiadina();
            yield break;
        }
        yield return VersaCarne(porzioni);

        // 3. Il resto, nell'ordine in cui l'ha chiesto
        foreach (Ingrediente i in cliente.Ordine.Richiesti)
        {
            if (i.usaCottura) continue;
            yield return Condisci(piadina, i);
            if (Aspetta(cliente)) continue;
            ButtaPiadina();
            yield break;
        }

        // 4. Carta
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
                yield return new WaitForSeconds(secondiPerGesto * 0.6f);
            }

            if (!Aspetta(cliente))
            {
                ButtaPiadina();
                yield break;
            }
        }
        yield return VaiEGuarda(PuntoPreparazione);
        yield return new WaitForSeconds(secondiPerGesto * 0.6f);
        piadina.Incarta();
        piadina.transform.localPosition = new Vector3(PostoPiadina.x, 0.057f, PostoPiadina.y);
        piadina.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Arrotolato, sdraiato sul piano
        yield return new WaitForSeconds(0.3f);

        // 5. Pronto da consegnare
        pronto = piadina.GetComponent<OggettoRaccoglibile>();
        piadina = null;
        Prendi(pronto);
        yield return Appoggia();
        servito = cliente;
        Locale.Assegna(pronto, cliente);
    }

    /// <summary>Riempie il piatto finché ha almeno quelle porzioni. serve dice se vale ancora la pena.</summary>
    private IEnumerator TagliaNelPiatto(int porzioni, Func<bool> serve)
    {
        if (piatto == null || piatto.Porzioni >= porzioni) yield break;

        while (serve() && piatto.Porzioni < porzioni)
        {
            Girarrosto g = null;
            yield return TrovaPiena<Girarrosto>(x => true, trovato => g = trovato);
            if (g == null)
            {
                Avvisa("la carne è finita");
                yield return new WaitForSeconds(1f);
                continue;
            }

            // Prende il piatto dal bancone e va allo spiedo
            occupato = true;
            if (gesto == Gesto.Niente)
            {
                yield return VaiEGuarda(PuntoPiatto);
                Cambia(Gesto.PortaPiatto);
            }
            yield return VaiEGuarda(g.transform.position);
            if (!g.Acceso) g.Commuta();
            if (Cottura.EBruciata(g.CotturaAttuale)) g.ScartaStrato();

            while (serve() && piatto.Porzioni < porzioni && g != null && g.Quantita > 0 && !Cottura.ECruda(g.CotturaAttuale))
            {
                spiedo = g;
                Cambia(Gesto.Taglia);
                yield return new WaitForSeconds(secondiPerTaglio);
                if (g.TagliaPorzione(out float cottura))
                {
                    piatto.Aggiungi(cottura);
                    GestoreSuoni.Riproduci(Suono.Carne, transform.position);
                }
            }
            Cambia(Gesto.PortaPiatto);
            if (piatto.Porzioni < porzioni) yield return new WaitForSeconds(0.4f); // Aspetta che cuocia
        }

        if (gesto == Gesto.Niente) yield break;
        yield return VaiEGuarda(PuntoPreparazione);
        if (piadina == null) Cambia(Gesto.Niente); // Era solo una scorta: posa il piatto
    }

    private IEnumerator VersaCarne(int porzioni)
    {
        if (piatto == null) yield break;
        yield return VaiEGuarda(PuntoPreparazione);
        Cambia(Gesto.Versa);
        yield return new WaitForSeconds(0.45f);
        for (int i = 0; i < porzioni; i++)
        {
            piatto.Versa(piadina);
            yield return new WaitForSeconds(0.45f);
        }
        Cambia(Gesto.Niente);
        GestoreSuoni.Riproduci(Suono.Posa, PuntoPiatto);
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
        yield return new WaitForSeconds(secondiPerGesto * 0.7f);
        if (kebab == null || !d.PrendiUna()) yield break;
        d.MettiSu(kebab);
        yield return new WaitForSeconds(0.35f);
    }

    private void ButtaPiadina()
    {
        if (piadina != null) Destroy(piadina.gameObject);
        piadina = null;
        Cambia(Gesto.Niente);
    }

    // ---------- Piatto e affettatrice ----------

    // Sul bancone, in metri dal centro: di lato e verso la cucina. Piadina e piatto stanno affiancati
    private static readonly Vector2 PostoPiadina = new Vector2(-0.55f, 0.17f);
    private static readonly Vector2 PostoPiatto = new Vector2(-0.09f, 0.25f);

    private Vector3 PuntoPreparazione => Locale.PuntoSulBancone(PostoPiadina.x, PostoPiadina.y);
    private Vector3 PuntoPiatto => Locale.PuntoSulBancone(PostoPiatto.x, PostoPiatto.y);

    /// <summary>
    /// Il cuoco ha un piatto tutto suo, così non si litiga con il giocatore. Non si può
    /// raccogliere e non finisce nei salvataggi.
    /// </summary>
    private void PreparaAttrezzi()
    {
        piano = new GameObject("Piano del cuoco").transform;
        piano.SetPositionAndRotation(Locale.PuntoSulBancone(0f, 0f), Locale.Bancone.rotation);

        Catalogo catalogo = GestoreSalvataggio.Catalogo;
        OggettoRaccoglibile modello = catalogo != null ? catalogo.TrovaOggetto("piatto_carne") : null;
        if (modello == null) return;

        OggettoRaccoglibile o = Instantiate(modello, PuntoPiatto, Quaternion.identity);
        o.name = "Piatto del cuoco";
        piatto = o.GetComponent<PiattoCarne>();
        affettatrice = new AttrezzoInMano(piatto.Affettatrice, transform, 0f, 0f);
        presaPiatto = new GameObject("Presa").transform;
        presaPiatto.SetParent(piatto.transform, false);
        presaPiatto.localPosition = new Vector3(-0.17f, 0f, 0f);
        Cambia(Gesto.Niente);
    }

    private void OnDestroy()
    {
        if (piano != null) Destroy(piano.gameObject); // Con lui piatto e piadina, se ci sono sopra
    }

    private void Cambia(Gesto nuovo)
    {
        gesto = nuovo;
        if (piatto == null) return;

        tempoGesto = 0f;
        bool sulBancone = gesto == Gesto.Niente;
        if (sulBancone) piatto.Oggetto.CediA(piano, new Vector3(PostoPiatto.x, 0.02f, PostoPiatto.y), Quaternion.identity);
        else piatto.Oggetto.CediA(transform, piattoInMano, Quaternion.identity);

        affettatrice.Mostra(gesto == Gesto.Taglia);
        Animazione.PresaSinistra = sulBancone ? null : presaPiatto;
        Animazione.PresaDestra = gesto == Gesto.Taglia ? affettatrice.PresaDestra : null;
    }

    private void Update()
    {
        if (piatto == null || gesto == Gesto.Niente) return;
        tempoGesto += Time.deltaTime;

        if (gesto == Gesto.Versa)
        {
            // Si sporge e inclina il piatto verso la piadina
            float k = Mathf.SmoothStep(0f, 1f, tempoGesto / 0.4f);
            piatto.transform.localPosition = Vector3.Lerp(piattoInMano, new Vector3(-0.05f, 1.16f, 0.5f), k);
            piatto.transform.localRotation = Quaternion.Euler(38f * k, 0f, 0f);
        }
        else if (gesto == Gesto.Taglia && spiedo != null)
        {
            // La lama scorre su e giù lungo la carne, le fettine cadono nel piatto
            float su = 0.5f + 0.5f * Mathf.Sin(tempoGesto * 4.2f);
            affettatrice.Radice.localPosition = new Vector3(0.1f, Mathf.Lerp(1.12f, 1.62f, su), 0.44f);
            affettatrice.Radice.localRotation = Quaternion.identity;
            piatto.transform.localPosition = new Vector3(-0.02f, 1f, 0.42f);

            if (Time.time < prossimaFettina) return;
            prossimaFettina = Time.time + 0.11f;
            Vector3 lama = affettatrice.Radice.TransformPoint(new Vector3(0f, 0f, 0.12f));
            PezziInVolo.Lancia(piatto.Carne, Cottura.Colore(spiedo.CotturaAttuale), lama, piatto.transform.position, 1, 0.3f, 0.02f);
        }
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
                yield return Rifornisci(f, true);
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
            T vuota = Magazzino.Trova<T>(x => adatta(x) && CercaScatola(x, true) != null);
            if (vuota != null)
            {
                OggettoRaccoglibile sospeso = inMano; // Tiene la piadina con sé
                yield return Rifornisci(vuota, true);
                if (sospeso != null) Animazione.ConKebab = true;
                if (vuota.Quantita > 0) piena = vuota;
            }
        }
        trovata(piena);
    }

    /// <summary>
    /// Le scatole fuori dalla porta le lascia ai colleghi, se ce ne sono. Se però un cliente
    /// aspetta proprio quella merce (urgente), va a prenderla anche lì.
    /// </summary>
    private Scatola CercaScatola(IRifornibile dove, bool urgente)
    {
        Scatola scelta = null;
        foreach (IScorta x in Magazzino.Tutte)
        {
            if (!(x is Scatola s) || !dove.PuoRicevere(s) || !Locale.Disponibile(s, this)) continue;
            if (!urgente && Locale.QualcunoPortaScatole && !AreaArredabile.Contiene(s.transform.position)) continue;
            if (scelta == null || s.transform.position.y > scelta.transform.position.y + 0.05f) scelta = s; // Prima quelle in cima
        }
        return scelta;
    }

    /// <summary>Porta una scatola alla postazione. Se avanza qualcosa la rimette dov'era, se è vuota la butta.</summary>
    private IEnumerator Rifornisci(IRifornibile dove, bool urgente)
    {
        Scatola s = CercaScatola(dove, urgente);
        if (s == null) yield break;
        occupato = true;
        Gesto prima = gesto;
        if (gesto != Gesto.Niente) Cambia(Gesto.Niente); // Per la scatola servono due mani
        Locale.Prenota(s, this);

        Transform t = s.transform;
        yield return VaiAccanto(t.position, 0.75f);
        yield return new WaitForSeconds(secondiPerGesto * 0.6f);
        if (s == null || s.Vuota || !s.isActiveAndEnabled || s.GetComponent<OggettoRaccoglibile>().InMano)
        {
            Locale.Libera(this);
            Cambia(prima);
            yield break;
        }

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
            OggettoRaccoglibile vuota = ScatolaInMano;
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
        Locale.Libera(this);
        Cambia(prima);
    }

    // ---------- Tempo libero e chiusura ----------

    private IEnumerator TempoLibero(bool clienteInAttesa)
    {
        // Durante il turno lo spiedo resta sempre acceso, a fiamma bassa: lo spegne solo alla chiusura
        foreach (Girarrosto g in Girarrosto.Tutti)
        {
            g.Sorvegliato = true;
            if (g.Quantita == 0 || g.Acceso) continue;

            occupato = true;
            yield return VaiEGuarda(g.transform.position);
            if (g != null && !g.Acceso) g.Commuta();
            yield break;
        }
        if (clienteInAttesa) yield break;

        foreach (Forno f in Forno.Tutti)
        {
            if (f.PrimaBruciata() == null) continue;
            yield return SvuotaBruciato(f);
            yield break;
        }

        // Un po' di carne già tagliata, per servire più in fretta
        if (piatto != null && piatto.Porzioni < ScortaNelPiatto
            && Magazzino.Trova<Girarrosto>(x => x.Quantita > 0 && x.CotturaAttuale >= Cottura.Ideale) != null)
        {
            yield return TagliaNelPiatto(ScortaNelPiatto, () => !Aspetta(Locale.Clienti.PrimoDellaFila));
            yield break;
        }

        IRifornibile scarsa = Magazzino.Trova<IRifornibile>(x => x.ScortaBassa && CercaScatola(x, false) != null);
        if (scarsa != null) yield return Rifornisci(scarsa, false);
    }

    protected override IEnumerator UltimiLavori()
    {
        RestituisciCarne();
        foreach (Girarrosto g in new List<Girarrosto>(Girarrosto.Tutti))
        {
            if (g == null) continue;
            if (g.Acceso)
            {
                yield return VaiEGuarda(g.transform.position);
                yield return new WaitForSeconds(0.4f);
                if (g != null && g.Acceso) g.Commuta();
            }
            if (g != null) g.Sorvegliato = false;
        }
    }

    /// <summary>La carne avanzata passa nel piatto del locale, se c'è posto: domani è ancora buona.</summary>
    private void RestituisciCarne()
    {
        if (piatto == null || piatto.Porzioni == 0) return;
        foreach (OggettoRaccoglibile o in OggettoRaccoglibile.Tutti)
        {
            if (!o.TryGetComponent(out PiattoCarne altro)) continue;
            while (piatto.Porzioni > 0 && !altro.Pieno) altro.Aggiungi(piatto.TogliUna());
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
        ButtaPiadina();
        Butta();
    }

    private void Avvisa(string cosa)
    {
        if (Time.time < prossimoAvviso) return;
        prossimoAvviso = Time.time + PausaAvvisi;
        Notifiche.MostraErrore("Cuoco: " + cosa);
    }
}
