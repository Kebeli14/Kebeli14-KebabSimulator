using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pianta della città, in metri. Il locale va da x -5 a 5 e da z -5 a 7: la strada corre
/// davanti, verso -Z, e il giardino è alla sua destra.
/// </summary>
public static class ModelloCitta
{
    public struct Blocco
    {
        public string materiale;
        public Vector3 centro, misura;
        public float tegolaU, tegolaV; // Metri coperti da una ripetizione della texture
        public bool solido;
    }

    public const float MetaStrada = 37f;          // Metà lunghezza del terreno
    public const float FineVisibile = 33f;        // Dove i portici chiudono la vista
    public const float MarciapiedeVicino = -6.75f;
    public const float MarciapiedeLontano = -16.6f;
    public const float CorsiaVicina = -9.9f;
    public const float CorsiaLontana = -12.1f;
    public const float Parcheggio = -14.2f;
    public const float QuotaStrada = -0.12f;

    // Giardino
    public static readonly Vector3 GiardinoMin = new Vector3(5.2f, 0f, -5f);
    public static readonly Vector3 GiardinoMax = new Vector3(14.6f, 0f, 7.2f);
    public const float CancelloX = 9.9f;
    public const float CancelloLargo = 2.4f;

    public static readonly float[] LampioniVicini = { -26f, -15f, -6.5f, 7f, 16f, 26f };
    public static readonly float[] LampioniLontani = { -20f, -9f, 3f, 14f, 25f };
    public static readonly float[] AlberiVicini = { -20.5f, -10.5f, 12f, 21f };
    public static readonly float[] AlberiLontani = { -25f, -14f, -3f, 9f, 20f };

    public static List<Blocco> Blocchi()
    {
        List<Blocco> b = new List<Blocco>();

        // Terreno
        Da(b, "Terra", -MetaStrada, -0.6f, -29f, MetaStrada, -0.35f, 22f, 1f, 1f, false);
        Da(b, "strada_marciapiede", -MetaStrada, -0.3f, -8.2f, MetaStrada, 0f, -5f, 1.6f, 1.6f, true);
        Da(b, "Cordolo", -MetaStrada, -0.3f, -8.35f, MetaStrada, 0f, -8.2f, 1f, 1f, true);
        Da(b, "strada_asfalto", -MetaStrada, -0.35f, -15.2f, MetaStrada, QuotaStrada, -8.35f, 3f, 3f, true);
        Da(b, "Cordolo", -MetaStrada, -0.3f, -15.35f, MetaStrada, 0f, -15.2f, 1f, 1f, true);
        Da(b, "strada_marciapiede", -MetaStrada, -0.3f, -18f, MetaStrada, 0f, -15.35f, 1.6f, 1.6f, true);

        // Segnaletica
        for (float x = -34f; x < 34f; x += 4f)
        {
            if (x > -15f && x < -9f) continue; // Lascia spazio alle strisce pedonali
            Da(b, "Segnaletica", x, QuotaStrada, -11.06f, x + 2f, QuotaStrada + 0.004f, -10.94f, 1f, 1f, false);
        }
        Da(b, "Segnaletica", -8f, QuotaStrada, -13.14f, 34f, QuotaStrada + 0.004f, -13.06f, 1f, 1f, false);
        for (int i = 0; i < 7; i++)
        {
            float z = -8.8f - i * 0.95f;
            Da(b, "Segnaletica", -13.5f, QuotaStrada, z - 0.5f, -10.5f, QuotaStrada + 0.004f, z, 1f, 1f, false);
        }

        // Palazzi di fronte: larghezza, piani sopra il negozio, facciata
        float[] larghi = { 12.8f, 12.8f, 6.4f, 12.8f, 12.8f, 12.8f };
        int[] piani = { 4, 3, 5, 3, 4, 3 };
        int[] stili = { 1, 2, 4, 3, 1, 2 };
        float inizio = -35.2f;
        for (int i = 0; i < larghi.Length; i++)
        {
            Palazzo(b, inizio, inizio + larghi[i], -28f, -18f, piani[i], stili[i], true);
            inizio += larghi[i];
        }
        int negozio = 0;
        for (float x = -35.2f; x < 35f; x += 6.4f) Negozio(b, x, -18f, negozio++, false);

        // Vicini del locale
        Palazzo(b, -34f, -21.2f, -5f, 7.8f, 4, 3, true);
        Palazzo(b, -21.2f, -5.2f, -5f, 7.8f, 3, 4, true);
        for (int i = 0; i < 2; i++) Negozio(b, -34f + i * 6.4f, -5f, i + 1, true);
        for (int i = 0; i < 2; i++) Negozio(b, -21.2f + i * 6.4f, -5f, i + 3, true);
        Palazzo(b, 14.6f, 33.8f, -5f, 7.8f, 3, 2, true);
        for (int i = 0; i < 3; i++) Negozio(b, 14.6f + i * 6.4f, -5f, i + 2, true);
        Palazzo(b, 2f, 18f, 12f, 21.6f, 4, 1, true); // Sul retro, dietro il giardino

        // Il palazzo sopra il locale
        Da(b, "facciata_1", -5.2f, 4.16f, -5.15f, 5.2f, 13.76f, 7.65f, 10.4f / 3f, 3.2f, true);
        Da(b, "Cornice", -5.4f, 13.76f, -5.4f, 5.4f, 14.1f, 7.9f, 1f, 1f, false);
        Da(b, "Intonaco ocra", 5.155f, 0f, -5.15f, 5.2f, 4.16f, 7.15f, 3f, 3f, false); // Lato giardino
        Da(b, "Insegna", -5.2f, 2.5f, -5.14f, 5.2f, 4.16f, -5.02f, 1f, 1f, false);
        foreach (float s in new[] { -1f, 1f })
        {
            Centro(b, "muro_mattoni", s * 3.15f, 0.35f, -5.03f, 4.1f, 0.7f, 0.06f, 1f, false);
            Centro(b, "Insegna", s * 5.05f, 1.6f, -5.03f, 0.3f, 1.8f, 0.06f, 1f, false);
        }

        // Portici che chiudono la strada: auto e pedoni compaiono dal buio
        foreach (float s in new[] { -1f, 1f })
        {
            Centro(b, "facciata_4", s * (FineVisibile + 0.8f), 9.8f, -11.5f, 1.6f, 9.6f, 13f, 3.25f, true);
            Centro(b, "Cornice", s * (FineVisibile + 0.8f), 4.9f, -11.5f, 1.8f, 0.3f, 13f, 1f, false);
            Centro(b, "Buio", s * (FineVisibile + 1.5f), 2.4f, -11.5f, 0.05f, 5.1f, 13f, 1f, false);
        }

        Giardino(b);
        return b;
    }

    private static void Giardino(List<Blocco> b)
    {
        Vector3 m = GiardinoMin, n = GiardinoMax;
        Da(b, "giardino_prato", m.x, -0.3f, m.z, n.x, 0f, n.z, 2.5f, 2.5f, true);
        Da(b, "muro_mattoni", m.x, 0f, n.z, n.x, 2.6f, n.z + 0.25f, 1f, 1f, true);
        Da(b, "Cordolo", m.x, 2.6f, n.z - 0.05f, n.x, 2.7f, n.z + 0.3f, 1f, 1f, false);

        // Siepe verso la strada, con il varco del cancello
        float sx = CancelloX - CancelloLargo / 2f, dx = CancelloX + CancelloLargo / 2f;
        Da(b, "Foglie", m.x, 0f, m.z + 0.02f, sx - 0.35f, 1.05f, m.z + 0.42f, 1f, 1f, true);
        Da(b, "Foglie", dx + 0.35f, 0f, m.z + 0.02f, n.x, 1.05f, m.z + 0.42f, 1f, 1f, true);
        Da(b, "muro_mattoni", sx - 0.35f, 0f, m.z, sx, 1.5f, m.z + 0.4f, 1f, 1f, true);
        Da(b, "muro_mattoni", dx, 0f, m.z, dx + 0.35f, 1.5f, m.z + 0.4f, 1f, 1f, true);
        Da(b, "Cordolo", sx - 0.4f, 1.5f, m.z - 0.05f, sx + 0.05f, 1.58f, m.z + 0.45f, 1f, 1f, false);
        Da(b, "Cordolo", dx - 0.05f, 1.5f, m.z - 0.05f, dx + 0.4f, 1.58f, m.z + 0.45f, 1f, 1f, false);

        // Vialetto di lastre
        for (int i = 0; i < 6; i++) Centro(b, "strada_marciapiede", CancelloX, 0.004f, m.z + 0.6f + i * 0.95f, 1.3f, 0.012f, 0.75f, 1.6f, false);
    }

    /// <summary>Piani superiori con finestre e cornicione. Il piano terra lo copre Negozio.</summary>
    private static void Palazzo(List<Blocco> b, float x0, float x1, float z0, float z1, int piani, int stile, bool solido)
    {
        float alto = 3.2f * (piani + 1);
        Da(b, "facciata_" + stile, x0, 0f, z0, x1, alto, z1, 3.2f, 3.2f, solido);
        Da(b, "Cornice", x0 - 0.15f, alto, z0 - 0.2f, x1 + 0.15f, alto + 0.35f, z1 + 0.2f, 1f, 1f, false);
    }

    /// <summary>Vetrina larga 6,4 metri appoggiata alla facciata. versoStrada = true se la strada è verso -Z.</summary>
    private static void Negozio(List<Blocco> b, float x0, float z, int numero, bool versoStrada)
    {
        float spessore = versoStrada ? -0.06f : 0.06f;
        Da(b, "negozio_" + (numero % 4 + 1), x0, 0f, Mathf.Min(z, z + spessore), x0 + 6.4f, 3.2f, Mathf.Max(z, z + spessore), 6.4f, 3.2f, false);
    }

    private static void Da(List<Blocco> b, string m, float x0, float y0, float z0, float x1, float y1, float z1, float u, float v, bool solido)
    {
        b.Add(new Blocco
        {
            materiale = m, solido = solido, tegolaU = u, tegolaV = v,
            centro = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f),
            misura = new Vector3(x1 - x0, y1 - y0, z1 - z0)
        });
    }

    private static void Centro(List<Blocco> b, string m, float x, float y, float z, float lx, float ly, float lz, float tegola, bool solido)
    {
        b.Add(new Blocco { materiale = m, solido = solido, tegolaU = tegola, tegolaV = m.StartsWith("facciata") ? 3.2f : tegola, centro = new Vector3(x, y, z), misura = new Vector3(lx, ly, lz) });
    }

    /// <summary>
    /// Parallelepipedo centrato sull'origine con la texture in metri veri. Le facce guardate
    /// da fuori hanno sempre la scritta nel verso giusto.
    /// </summary>
    public static void CreaScatola(Vector3 m, float tu, float tv, List<Vector3> v, List<float[]> uv, List<int> t)
    {
        float x = m.x / 2f, y = m.y / 2f, z = m.z / 2f;
        // Per ogni faccia, vista da fuori: basso-sinistra, basso-destra, alto-destra, alto-sinistra
        Faccia(v, uv, t, new Vector3(-x, -y, -z), new Vector3(x, -y, -z), new Vector3(x, y, -z), new Vector3(-x, y, -z), m.x / tu, m.y / tv);
        Faccia(v, uv, t, new Vector3(x, -y, z), new Vector3(-x, -y, z), new Vector3(-x, y, z), new Vector3(x, y, z), m.x / tu, m.y / tv);
        Faccia(v, uv, t, new Vector3(x, -y, -z), new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(x, y, -z), m.z / tu, m.y / tv);
        Faccia(v, uv, t, new Vector3(-x, -y, z), new Vector3(-x, -y, -z), new Vector3(-x, y, -z), new Vector3(-x, y, z), m.z / tu, m.y / tv);
        Faccia(v, uv, t, new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), new Vector3(-x, y, z), m.x / tu, m.z / tv);
        Faccia(v, uv, t, new Vector3(-x, -y, z), new Vector3(x, -y, z), new Vector3(x, -y, -z), new Vector3(-x, -y, -z), m.x / tu, m.z / tv);
    }

    private static void Faccia(List<Vector3> v, List<float[]> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float w)
    {
        int i = v.Count;
        v.AddRange(new[] { a, b, c, d });
        uv.Add(new[] { 0f, 0f });
        uv.Add(new[] { u, 0f });
        uv.Add(new[] { u, w });
        uv.Add(new[] { 0f, w });
        t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
    }

    // ---------- Oggetti ripetuti ----------

    /// <summary>Lampione alto 4,4 metri: il braccio va verso -Z. La "tinta" è il globo luminoso.</summary>
    public static ModelloArredi.Scheda Lampione()
    {
        return new ModelloArredi.Scheda()
            .Cilindro("Telaio", 0f, 0.15f, 0f, 0.26f, 0.3f, 0.26f)
            .Cilindro("Telaio", 0f, 2.2f, 0f, 0.1f, 4.1f, 0.1f)
            .Cilindro("Telaio", 0f, 4.25f, -0.35f, 0.06f, 0.8f, 0.06f, false, 90f)
            .Cilindro("Telaio", 0f, 4.22f, -0.7f, 0.3f, 0.08f, 0.3f, false)
            .Sfera("tinta", 0f, 4.08f, -0.7f, 0.28f, 0.26f, 0.28f, false);
    }

    public static ModelloArredi.Scheda Albero()
    {
        return new ModelloArredi.Scheda()
            .Cubo("Cordolo", 0f, 0.05f, 0f, 1.1f, 0.1f, 1.1f, false)
            .Cubo("Terra", 0f, 0.06f, 0f, 0.95f, 0.1f, 0.95f, false)
            .Cilindro("Legno", 0f, 1.3f, 0f, 0.2f, 2.5f, 0.2f)
            .Sfera("Foglie", 0f, 3.3f, 0f, 2.1f, 1.9f, 2.1f, false)
            .Sfera("Foglie", 0.5f, 4.1f, 0.2f, 1.5f, 1.4f, 1.5f, false)
            .Sfera("Foglie", -0.5f, 3.9f, -0.25f, 1.5f, 1.3f, 1.5f, false);
    }

    /// <summary>Auto con il muso verso +Z e l'origine a terra. La "tinta" è la carrozzeria.</summary>
    public static ModelloArredi.Scheda Auto()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cubo("tinta", 0f, 0.56f, 0f, 1.74f, 0.5f, 4.1f)
            .Cubo("tinta", 0f, 0.84f, -0.1f, 1.66f, 0.1f, 3.5f, false)
            .Cubo("Vetri auto", 0f, 1.09f, -0.3f, 1.5f, 0.42f, 1.9f)
            .Cubo("Vetri auto", 0f, 1.03f, 0.66f, 1.44f, 0.06f, 0.75f, false, 35f)
            .Cubo("tinta", 0f, 1.33f, -0.35f, 1.46f, 0.07f, 1.65f, false)
            .Cubo("Telaio", 0f, 0.36f, 2.05f, 1.7f, 0.2f, 0.12f, false)
            .Cubo("Telaio", 0f, 0.36f, -2.05f, 1.7f, 0.2f, 0.12f, false);
        foreach (float x in new[] { -1f, 1f })
        {
            s.Cubo("Fari", x * 0.62f, 0.62f, 2.05f, 0.34f, 0.15f, 0.04f, false)
                .Cubo("Rosso", x * 0.66f, 0.64f, -2.05f, 0.3f, 0.14f, 0.04f, false)
                .Cubo("tinta", x * 0.72f, 1.09f, -0.35f, 0.05f, 0.44f, 0.1f, false);
            foreach (float z in new[] { -1.28f, 1.3f })
            {
                s.Cilindro("Gomma", x * 0.8f, 0.32f, z, 0.64f, 0.22f, 0.64f, false, 0f, 90f)
                    .Cilindro("Acciaio", x * 0.9f, 0.32f, z, 0.36f, 0.04f, 0.36f, false, 0f, 90f);
            }
        }
        return s;
    }

    /// <summary>Un'anta del cancello, con il cardine sull'origine.</summary>
    public static ModelloArredi.Scheda AntaCancello(float verso)
    {
        float l = CancelloLargo / 2f - 0.02f;
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cubo("Legno", verso * l / 2f, 0.3f, 0f, l, 0.1f, 0.05f)
            .Cubo("Legno", verso * l / 2f, 1f, 0f, l, 0.1f, 0.05f);
        for (int i = 0; i < 7; i++) s.Cubo("Legno", verso * (0.08f + i * (l - 0.16f) / 6f), 0.68f, -0.035f, 0.12f, 1.15f, 0.03f);
        return s;
    }
}
