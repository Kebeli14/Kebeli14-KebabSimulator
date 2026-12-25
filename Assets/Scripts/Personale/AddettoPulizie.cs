using System.Collections;
using UnityEngine;

/// <summary>
/// Sparecchia i tavoli, butta i rifiuti e toglie le macchie, partendo da ciò che ha più vicino.
/// Se arrivano consegne le porta accanto al bancone. Usa il mocio per il pavimento e la spugna per i muri. Quando è tutto pulito aspetta
/// in un punto libero della sala, girato verso il locale.
/// </summary>
public class AddettoPulizie : Dipendente
{
    private enum Gesto { Niente, PortaMocio, PassaMocio, Strofina }

    [SerializeField, Min(0.1f)] private float secondiPerRifiuto = 1f;
    [SerializeField, Min(0.1f)] private float secondiPerMacchia = 2.5f;

    private const float DistanzaLavoro = 0.8f; // Dove arrivano le frange del mocio
    private const float PausaSuono = 0.45f;
    private const float LungoMocio = 1f;       // Dal centro del manico alle frange

    private AttrezzoInMano mocio;
    private AttrezzoInMano spugna;
    private Gesto gesto;
    private float tempoGesto;
    private float prossimoSuono;

    protected override IEnumerator Lavora()
    {
        CreaAttrezzi();
        while (true)
        {
            Component sporco = PiuVicino();
            if (sporco == null)
            {
                // Tutto pulito: porta dentro le consegne, oppure riposa
                Cambia(Gesto.Niente);
                Scatola consegna = Locale.ScatolaDaPortare(this);
                if (consegna != null) yield return PortaDentro(consegna);
                else yield return Riposa();
                continue;
            }

            Macchia macchia = sporco as Macchia;
            Cambia(macchia != null && !macchia.SulMuro ? Gesto.PortaMocio : Gesto.Niente);
            yield return VaiAccanto(sporco.transform.position, DistanzaLavoro);

            // Nel frattempo può averci pensato il giocatore
            if (sporco == null) continue;
            if (macchia != null) Cambia(macchia.SulMuro ? Gesto.Strofina : Gesto.PassaMocio);
            yield return new WaitForSeconds(macchia != null ? secondiPerMacchia : secondiPerRifiuto);

            if (sporco == null) continue;
            if (macchia != null)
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

    private IEnumerator Riposa()
    {
        Vector3 posto = Locale.PuntoRiposo;
        Vector3 distanza = posto - transform.position;
        distanza.y = 0f;
        if (distanza.magnitude > 0.4f) yield return Vai(posto);
        yield return Guarda(Locale.CentroSala);
        yield return new WaitForSeconds(1f);
    }

    protected override void PrimaDiUscire() => Cambia(Gesto.Niente);

    // ---------- Attrezzi ----------

    private void CreaAttrezzi()
    {
        Catalogo catalogo = GestoreSalvataggio.Catalogo;
        if (catalogo == null) return;
        OggettoRaccoglibile modelloMocio = catalogo.TrovaOggetto("mocio");
        OggettoRaccoglibile modelloSpugna = catalogo.TrovaOggetto("spugna");
        if (modelloMocio != null) mocio = new AttrezzoInMano(modelloMocio, transform, 0.3f, 0.08f);
        if (modelloSpugna != null) spugna = new AttrezzoInMano(modelloSpugna, transform, 0f, 0f);
    }

    private void Cambia(Gesto nuovo)
    {
        gesto = nuovo;
        tempoGesto = 0f;
        bool conMocio = gesto == Gesto.PortaMocio || gesto == Gesto.PassaMocio;
        mocio?.Mostra(conMocio);
        spugna?.Mostra(gesto == Gesto.Strofina);

        AttrezzoInMano usato = conMocio ? mocio : gesto == Gesto.Strofina ? spugna : null;
        Animazione.PresaDestra = usato?.PresaDestra;
        Animazione.PresaSinistra = gesto == Gesto.PassaMocio ? usato?.PresaSinistra : null; // L'altra mano serve solo per lavare
        MuoviAttrezzo();
    }

    private void Update()
    {
        tempoGesto += Time.deltaTime;
        MuoviAttrezzo();

        if (gesto != Gesto.PassaMocio && gesto != Gesto.Strofina) return;
        if (Time.time < prossimoSuono) return;
        prossimoSuono = Time.time + PausaSuono;
        GestoreSuoni.Riproduci(Suono.Strofina, transform.position + transform.forward * DistanzaLavoro);
    }

    /// <summary>Le posizioni sono rispetto ai piedi, con il viso verso +Z.</summary>
    private void MuoviAttrezzo()
    {
        if (gesto == Gesto.PortaMocio && mocio != null)
        {
            // Dritto accanto al corpo, con le frange sollevate da terra
            mocio.Radice.localPosition = new Vector3(0.3f, 1.08f, 0.34f);
            mocio.Radice.localRotation = Quaternion.identity;
        }
        else if (gesto == Gesto.PassaMocio && mocio != null)
        {
            // Le mani restano ferme davanti al petto, le frange vanno da una parte all'altra
            Vector3 mani = new Vector3(0.03f, 1.05f, 0.36f);
            Vector3 frange = new Vector3(Mathf.Sin(tempoGesto * 4.5f) * 0.24f, 0.01f, DistanzaLavoro + Mathf.Sin(tempoGesto * 9f) * 0.05f);
            Vector3 manico = (mani - frange).normalized;
            mocio.Radice.localPosition = frange + manico * LungoMocio;
            mocio.Radice.localRotation = Quaternion.FromToRotation(Vector3.up, manico);
        }
        else if (gesto == Gesto.Strofina && spugna != null)
        {
            float t = tempoGesto * 7f;
            spugna.Radice.localPosition = new Vector3(0.12f + Mathf.Cos(t) * 0.1f, 1.38f + Mathf.Sin(t) * 0.1f, 0.5f);
            spugna.Radice.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }

    // ---------- Cosa pulire ----------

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
