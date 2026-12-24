using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modalità arredo: piazza i mobili comprati al computer e sposta o vende quelli già nel locale.
/// B entra ed esce. Si usa solo a locale chiuso, quando non ci sono clienti.
/// </summary>
public class ModalitaArredo : MonoBehaviour
{
    private enum Fase { Spenta, Scelta, NuovoArredo, Spostamento }

    [Header("Collegamenti")]
    [SerializeField] private Interazione interazione;
    [SerializeField] private Portafoglio portafoglio;
    [SerializeField] private GestoreGiornata giornata;
    [SerializeField] private GestoreClienti clienti;
    [SerializeField] private NavigazioneLocale navigazione;

    [Header("Anteprima")]
    [SerializeField] private Material materialeValido;
    [SerializeField] private Material materialeVietato;

    [Header("Posizionamento")]
    [SerializeField] private float distanzaMassima = 5f;
    [SerializeField] private float grigliaPavimento = 0.25f;
    [SerializeField] private float grigliaPiano = 0.05f;
    [SerializeField] private float grigliaParete = 0.1f;
    [SerializeField] private float scattoRotazione = 45f;
    [SerializeField] private float rotazioneRotella = 5f;

    private Fase fase = Fase.Spenta;
    private Fantasma fantasma;
    private Arredo daComprare;
    private int coloreScelto;

    private OggettoPiazzabile selezionato;                                 // Ciò che si sta spostando
    private readonly List<Transform> carico = new List<Transform>();       // Ciò che ha sopra e si muove con lui
    private readonly List<Renderer> disegniNascosti = new List<Renderer>();
    private readonly List<Collider> colliderNascosti = new List<Collider>();
    private readonly List<Behaviour> altriNascosti = new List<Behaviour>(); // Scritte e luci

    private float angolo;
    private Vector3 posizione;
    private Quaternion rotazione;
    private string problema; // Perché non si può piazzare qui, oppure null
    private bool cursoreBloccatoPrima;

    private Transform Occhi => interazione.transform;

    private void OnEnable() => GestoreSalvataggio.InizioCaricamento += Esci;
    private void OnDisable() => GestoreSalvataggio.InizioCaricamento -= Esci;

    private void Update()
    {
        bool bloccato = Cursor.lockState == CursorLockMode.Locked;
        // Il click che riporta il mouse nel gioco non deve anche piazzare un mobile
        bool comandiAttivi = bloccato && cursoreBloccatoPrima && !InputGioco.MenuAperto;
        cursoreBloccatoPrima = bloccato;
        if (!comandiAttivi) return;

        if (InputGioco.ArredoPremuto)
        {
            // Se il testo è già occupato è attiva un'altra modalità, per esempio la pittura
            if (fase == Fase.Spenta && interazione.TestoModalita != null) return;

            if (fase == Fase.Spenta) Entra();
            else Esci();
            return;
        }

        if (fase == Fase.Scelta) AggiornaScelta();
        else if (fase != Fase.Spenta) AggiornaPiazzamento();
    }

    // ---------- Entrare e uscire ----------

    private bool PuoArredare()
    {
        string motivo = null;
        if (giornata.StatoAttuale != GestoreGiornata.Stato.Chiuso) motivo = "Puoi arredare solo a locale chiuso";
        else if (clienti.CiSonoClienti) motivo = "Aspetta che escano gli ultimi clienti";
        else if (interazione.HaOggettoInMano) motivo = "Prima posa quello che hai in mano";

        if (motivo != null) Notifiche.MostraErrore(motivo);
        return motivo == null;
    }

    private void Entra()
    {
        if (PuoArredare()) fase = Fase.Scelta;
    }

    /// <summary>Annulla ciò che è in corso e torna al gioco normale.</summary>
    public void Esci()
    {
        AnnullaPiazzamento();
        fase = Fase.Spenta;
        interazione.TestoModalita = null;
    }

    /// <summary>Chiamato dal negozio. Si paga solo quando il mobile viene piazzato.</summary>
    public void IniziaAcquisto(Arredo arredo)
    {
        if (!PuoArredare()) return;
        if (!portafoglio.PuoSpendere(arredo.prezzo))
        {
            Notifiche.MostraErrore("Soldi insufficienti");
            return;
        }

        AnnullaPiazzamento();
        daComprare = arredo;
        coloreScelto = 0;
        angolo = AngoloVersoGiocatore();
        fantasma = new Fantasma(arredo.prefab.transform, carico);
        fase = Fase.NuovoArredo;
    }

    // ---------- Scelta di un mobile già piazzato ----------

    private void AggiornaScelta()
    {
        OggettoPiazzabile mirato = null;
        if (Physics.Raycast(Occhi.position, Occhi.forward, out RaycastHit colpito, distanzaMassima,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            mirato = colpito.collider.GetComponentInParent<OggettoPiazzabile>();
        }

        string testo = "MODALITÀ ARREDO\n";
        if (mirato == null)
        {
            interazione.TestoModalita = testo + "Guarda un mobile per spostarlo\n[B] Esci";
            return;
        }

        testo += mirato.Nome + "\n[Click] Sposta\n";
        if (mirato.Arredo != null) testo += "[X] Vendi per " + Euro.Formatta(mirato.Arredo.PrezzoRivendita) + "\n";
        interazione.TestoModalita = testo + "[B] Esci";

        if (InputGioco.ClickPremuto) IniziaSpostamento(mirato);
        else if (InputGioco.VendiPremuto && mirato.Arredo != null) Vendi(mirato);
    }

    private void Vendi(OggettoPiazzabile oggetto)
    {
        TrovaCarico(oggetto);
        bool occupato = carico.Count > 0;
        carico.Clear();
        if (occupato)
        {
            Notifiche.MostraErrore("Prima togli quello che c'è sopra");
            return;
        }

        portafoglio.Incassa(oggetto.Arredo.PrezzoRivendita);
        Notifiche.Mostra("Venduto: +" + Euro.Formatta(oggetto.Arredo.PrezzoRivendita));
        GestoreSuoni.Riproduci(Suono.Cassa);
        oggetto.Rimuovi(true);
        navigazione.Ricostruisci();
    }

    private void IniziaSpostamento(OggettoPiazzabile oggetto)
    {
        selezionato = oggetto;
        GestoreSuoni.Riproduci(Suono.Raccogli);
        coloreScelto = oggetto.IndiceColore;
        angolo = oggetto.transform.eulerAngles.y;
        TrovaCarico(oggetto);
        fantasma = new Fantasma(oggetto.transform, carico);

        // L'originale resta al suo posto, invisibile, finché non si conferma
        Nascondi(oggetto.transform);
        foreach (Transform t in carico) Nascondi(t);
        fase = Fase.Spostamento;
    }

    /// <summary>Cerca gli oggetti appoggiati sopra un bancone o un tavolo.</summary>
    private void TrovaCarico(OggettoPiazzabile oggetto)
    {
        carico.Clear();
        if (!oggetto.EPiano) return;

        Fantasma misura = new Fantasma(oggetto.transform, carico);
        Bounds b = misura.Ingombro;
        misura.Distruggi();

        // Una fetta sottile per ogni collider del mobile, appena sopra la sua faccia superiore
        foreach (Collider c in oggetto.GetComponentsInChildren<Collider>())
        {
            Vector3 centro = new Vector3(c.bounds.center.x, c.bounds.max.y + 0.06f, c.bounds.center.z);
            Vector3 meta = new Vector3(c.bounds.extents.x, 0.05f, c.bounds.extents.z);
            if (c.bounds.max.y < oggetto.transform.position.y + b.min.y + 0.3f) continue; // Base a terra

            foreach (Collider sopra in Physics.OverlapBox(centro, meta, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Transform t = OggettoAppoggiato(sopra, oggetto);
                if (t != null && !carico.Contains(t)) carico.Add(t);
            }
        }
    }

    private static Transform OggettoAppoggiato(Collider c, OggettoPiazzabile sotto)
    {
        Transform t = null;
        OggettoRaccoglibile raccoglibile = c.GetComponentInParent<OggettoRaccoglibile>();
        OggettoPiazzabile p = c.GetComponentInParent<OggettoPiazzabile>();
        if (raccoglibile != null) t = raccoglibile.transform;
        else if (p != null && p != sotto && p.Superficie == SuperficieArredo.Piano) t = p.transform;
        if (t == null) return null;

        // Conferma che poggi proprio su questo mobile e non su quello accanto
        bool appoggiato = Physics.Raycast(t.position + Vector3.up * 0.05f, Vector3.down, out RaycastHit h, 0.4f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return appoggiato && h.collider.GetComponentInParent<OggettoPiazzabile>() == sotto ? t : null;
    }

    // ---------- Piazzamento ----------

    private void AggiornaPiazzamento()
    {
        if (InputGioco.ClickDestroPremuto)
        {
            AnnullaPiazzamento();
            fase = Fase.Scelta;
            return;
        }

        SuperficieArredo superficie = selezionato != null ? selezionato.Superficie : daComprare.prefab.Superficie;
        if (superficie != SuperficieArredo.Parete)
        {
            if (InputGioco.RuotaPremuto)
            {
                angolo = Mathf.Round(angolo / scattoRotazione + 1f) * scattoRotazione;
                GestoreSuoni.Riproduci(Suono.RuotaMobile);
            }
            angolo += InputGioco.Rotella * rotazioneRotella;
        }

        Arredo scheda = selezionato != null ? selezionato.Arredo : daComprare;
        bool haColori = scheda != null && scheda.colori != null && scheda.colori.Length > 1;
        if (haColori && InputGioco.ColorePremuto)
        {
            coloreScelto = (coloreScelto + 1) % scheda.colori.Length;
            GestoreSuoni.Riproduci(Suono.Click);
        }

        problema = CalcolaPosto(superficie);
        fantasma.Muovi(posizione, rotazione);
        if (problema == null && fantasma.SiScontra()) problema = "C'è qualcosa in mezzo";
        fantasma.Colora(problema == null ? materialeValido : materialeVietato);

        ScriviIstruzioni(superficie, scheda, haColori);

        if (!InputGioco.ClickPremuto) return;
        if (problema != null) Notifiche.MostraErrore(problema);
        else if (selezionato != null) ConfermaSpostamento();
        else ConfermaAcquisto();
    }

    private void ScriviIstruzioni(SuperficieArredo superficie, Arredo scheda, bool haColori)
    {
        string testo = selezionato != null ? selezionato.Nome : daComprare.nome + "  " + Euro.Formatta(daComprare.prezzo);
        testo += "\n" + (problema ?? "[Click] Piazza");
        if (superficie != SuperficieArredo.Parete) testo += "\n[R] Ruota   [Rotella] Ruota poco";
        testo += "\n[Shift] Senza griglia";
        if (haColori) testo += "\n[C] Colore: <color=#" + ColorUtility.ToHtmlStringRGB(scheda.colori[coloreScelto]) + ">■■■</color>";
        interazione.TestoModalita = testo + "\n[Click destro] Annulla";
    }

    /// <summary>Calcola posizione e rotazione dal punto guardato. Restituisce il problema, o null se va bene.</summary>
    private string CalcolaPosto(SuperficieArredo superficie)
    {
        rotazione = Quaternion.Euler(0f, angolo, 0f);
        Bounds b = fantasma.Ingombro;

        bool colpito = Physics.Raycast(Occhi.position, Occhi.forward, out RaycastHit hit, distanzaMassima,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Vector3 punto = colpito ? hit.point : Occhi.position + Occhi.forward * distanzaMassima;
        OggettoPiazzabile mobile = colpito ? hit.collider.GetComponentInParent<OggettoPiazzabile>() : null;

        switch (superficie)
        {
            case SuperficieArredo.Pavimento:
                // Guardando un muro, il mobile si ferma davanti invece di entrarci
                if (colpito && Mathf.Abs(hit.normal.y) < 0.5f) punto += hit.normal * Mathf.Max(b.extents.x, b.extents.z);
                punto = Griglia(punto, grigliaPavimento);
                if (!TrovaPavimento(ref punto)) return Fallito(punto, "Qui non c'è pavimento");
                posizione = punto - Vector3.up * b.min.y;
                return AreaArredabile.Contiene(punto) ? null : "Puoi arredare solo il locale e il tuo giardino";

            case SuperficieArredo.Piano:
                if (!colpito || hit.normal.y < 0.9f || mobile == null || !mobile.EPiano) return Fallito(punto, "Va appoggiato su un bancone o un tavolo");
                punto = Griglia(punto, grigliaPiano);
                posizione = new Vector3(punto.x, hit.point.y - b.min.y, punto.z);
                return SiAppoggiaTutto(mobile, b) ? null : "Sporge dal bordo";

            case SuperficieArredo.Parete:
                if (!colpito || Mathf.Abs(hit.normal.y) > 0.1f || mobile != null
                    || hit.collider.GetComponentInParent<PortaLocale>() != null
                    || hit.collider.GetComponentInParent<OggettoRaccoglibile>() != null) return Fallito(punto, "Va appeso a una parete");
                rotazione = Quaternion.LookRotation(-hit.normal);
                posizione = GrigliaParete(hit.point, hit.normal) + hit.normal * b.max.z;
                return null;

            default:
                if (!colpito || hit.normal.y > -0.9f || mobile != null) return Fallito(punto, "Va appeso al soffitto");
                punto = Griglia(punto, grigliaPavimento);
                posizione = new Vector3(punto.x, hit.point.y - b.max.y, punto.z);
                return null;
        }
    }

    private string Fallito(Vector3 punto, string motivo)
    {
        posizione = punto;
        return motivo;
    }

    private static Vector3 Griglia(Vector3 p, float passo)
    {
        if (InputGioco.SenzaGriglia) return p;
        return new Vector3(Mathf.Round(p.x / passo) * passo, p.y, Mathf.Round(p.z / passo) * passo);
    }

    private Vector3 GrigliaParete(Vector3 p, Vector3 normale)
    {
        if (InputGioco.SenzaGriglia) return p;

        // Arrotonda solo lungo il muro e in altezza, mai verso l'interno del muro
        Vector3 lato = Vector3.Cross(Vector3.up, normale);
        float lungo = Vector3.Dot(p, lato);
        float alto = p.y;
        p += lato * (Mathf.Round(lungo / grigliaParete) * grigliaParete - lungo);
        p.y += Mathf.Round(alto / grigliaParete) * grigliaParete - alto;
        return p;
    }

    /// <summary>Scende dal punto fino al pavimento, ignorando mobili e oggetti.</summary>
    private static bool TrovaPavimento(ref Vector3 punto)
    {
        bool trovato = false;
        float altezza = float.MaxValue;
        foreach (RaycastHit h in Physics.RaycastAll(punto + Vector3.up * 0.2f, Vector3.down, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.normal.y < 0.9f || h.point.y > altezza) continue;
            if (h.collider.GetComponentInParent<OggettoPiazzabile>() != null || h.collider.GetComponentInParent<OggettoRaccoglibile>() != null) continue;
            altezza = h.point.y;
            trovato = true;
        }
        if (trovato) punto.y = altezza;
        return trovato;
    }

    /// <summary>Controlla che sotto i quattro angoli ci sia ancora il piano d'appoggio.</summary>
    private bool SiAppoggiaTutto(OggettoPiazzabile piano, Bounds b)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 angoloBase = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, b.min.y + 0.05f, (i & 2) == 0 ? b.min.z : b.max.z);
            angoloBase.x *= 0.9f; // Un minimo di sporgenza è accettabile
            angoloBase.z *= 0.9f;
            Vector3 mondo = posizione + rotazione * angoloBase;
            if (!Physics.Raycast(mondo, Vector3.down, out RaycastHit sotto, 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (sotto.collider.GetComponentInParent<OggettoPiazzabile>() != piano) return false;
        }
        return true;
    }

    private float AngoloVersoGiocatore() => Mathf.Round(Occhi.eulerAngles.y / 90f) * 90f;

    // ---------- Conferma ----------

    private void ConfermaAcquisto()
    {
        OggettoPiazzabile nuovo = Instantiate(daComprare.prefab, posizione, rotazione);
        nuovo.name = daComprare.nome;
        nuovo.ImpostaColore(coloreScelto);

        if (!PassaggioLibero(nuovo))
        {
            nuovo.Rimuovi(false);
            navigazione.Ricostruisci();
            return;
        }

        if (!portafoglio.Spendi(daComprare.prezzo))
        {
            nuovo.Rimuovi(false);
            navigazione.Ricostruisci();
            Notifiche.MostraErrore("Soldi insufficienti");
            return;
        }

        GestoreSuoni.Riproduci(Suono.PiazzaMobile, posizione);
        Notifiche.Mostra(daComprare.nome + ": -" + Euro.Formatta(daComprare.prezzo));

        AvvisaSeSenzaTavolo(nuovo);

        // Se i soldi bastano si continua con un altro uguale: comodo per le sedie
        if (portafoglio.PuoSpendere(daComprare.prezzo)) return;
        AnnullaPiazzamento();
        fase = Fase.Scelta;
    }

    private void ConfermaSpostamento()
    {
        Transform t = selezionato.transform;
        Vector3 vecchiaPosizione = t.position;
        Quaternion vecchiaRotazione = t.rotation;

        MostraNascosti();
        SpostaConCarico(posizione, rotazione);

        if (!PassaggioLibero(selezionato))
        {
            // Rimette tutto com'era e lascia scegliere un altro punto
            SpostaConCarico(vecchiaPosizione, vecchiaRotazione);
            navigazione.Ricostruisci();
            Nascondi(t);
            foreach (Transform c in carico) Nascondi(c);
            return;
        }

        selezionato.ImpostaColore(coloreScelto);
        GestoreSuoni.Riproduci(Suono.PiazzaMobile, posizione);
        AvvisaSeSenzaTavolo(selezionato);
        ChiudiPiazzamento();
        fase = Fase.Scelta;
    }

    private static void AvvisaSeSenzaTavolo(OggettoPiazzabile oggetto)
    {
        foreach (PostoASedere p in oggetto.GetComponentsInChildren<PostoASedere>())
        {
            if (!p.ServeTavolo || p.TrovaTavolo(out _, out _)) continue;
            Notifiche.Mostra("I clienti useranno la sedia solo se davanti ha un tavolo");
            return;
        }
    }

    private void SpostaConCarico(Vector3 nuovaPosizione, Quaternion nuovaRotazione)
    {
        Transform t = selezionato.transform;
        Vector3 origine = t.position;
        Quaternion giro = nuovaRotazione * Quaternion.Inverse(t.rotation);
        t.SetPositionAndRotation(nuovaPosizione, nuovaRotazione);

        foreach (Transform c in carico)
        {
            Vector3 p = nuovaPosizione + giro * (c.position - origine);
            Quaternion r = giro * c.rotation;
            if (c.TryGetComponent(out OggettoRaccoglibile o)) o.Sposta(p, r);
            else c.SetPositionAndRotation(p, r);
        }
    }

    /// <summary>Aggiorna i percorsi e controlla che i clienti arrivino ancora al bancone.</summary>
    private bool PassaggioLibero(OggettoPiazzabile oggetto)
    {
        if (oggetto.Superficie != SuperficieArredo.Pavimento) return true;

        Physics.SyncTransforms();
        navigazione.Ricostruisci();
        if (clienti.PercorsoLibero()) return true;

        Notifiche.MostraErrore("Bloccherebbe il passaggio dei clienti");
        return false;
    }

    // ---------- Pulizia ----------

    private void AnnullaPiazzamento()
    {
        if (fantasma == null) return;
        MostraNascosti();
        ChiudiPiazzamento();
    }

    private void ChiudiPiazzamento()
    {
        fantasma.Distruggi();
        fantasma = null;
        selezionato = null;
        daComprare = null;
        carico.Clear();
    }

    private void Nascondi(Transform t)
    {
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            disegniNascosti.Add(r);
        }
        foreach (Collider c in t.GetComponentsInChildren<Collider>())
        {
            if (!c.enabled) continue;
            c.enabled = false;
            colliderNascosti.Add(c);
        }

        NascondiAltri(t.GetComponentsInChildren<Canvas>());
        NascondiAltri(t.GetComponentsInChildren<Light>());

        // Senza collider gli oggetti sul bancone cadrebbero
        if (t.TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
    }

    private void NascondiAltri(Behaviour[] componenti)
    {
        foreach (Behaviour b in componenti)
        {
            if (!b.enabled) continue;
            b.enabled = false;
            altriNascosti.Add(b);
        }
    }

    private void MostraNascosti()
    {
        foreach (Behaviour b in altriNascosti) if (b != null) b.enabled = true;
        altriNascosti.Clear();
        foreach (Renderer r in disegniNascosti) if (r != null) r.enabled = true;
        foreach (Collider c in colliderNascosti) if (c != null) c.enabled = true;
        disegniNascosti.Clear();
        colliderNascosti.Clear();

        foreach (Transform t in carico)
        {
            if (t != null && t.TryGetComponent(out Rigidbody rb)) rb.isKinematic = false;
        }
    }
}
