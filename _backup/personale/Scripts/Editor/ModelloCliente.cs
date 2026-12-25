using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Descrizione del corpo di un cliente. Ogni parte è una forma morbida ottenuta
/// unendo anelli ovali dal basso verso l'alto. Misure in metri, viso verso +Z.
/// </summary>
public static class ModelloCliente
{
    /// <summary>Punto attorno a cui ruota una parte del corpo.</summary>
    public struct Snodo
    {
        public string nome, padre;
        public Vector3 posizione;
        public Snodo(string n, string p, float x, float y, float z) { nome = n; padre = p; posizione = new Vector3(x, y, z); }
    }

    public struct Parte
    {
        public string nome, snodo, colore;
        public Vector3 posizione;
        public float[,] anelli; // Per riga: altezza, larghezza X, profondità Z, spostamento in avanti
    }

    public static readonly Snodo[] Snodi =
    {
        new Snodo("Bacino", null, 0f, 0.92f, 0f),
        new Snodo("Busto", "Bacino", 0f, 0.03f, 0f),
        new Snodo("Testa", "Busto", 0f, 0.5f, 0f),
        new Snodo("SpallaSx", "Busto", -0.186f, 0.4f, 0f),
        new Snodo("SpallaDx", "Busto", 0.186f, 0.4f, 0f),
        new Snodo("GomitoSx", "SpallaSx", 0f, -0.28f, 0f),
        new Snodo("GomitoDx", "SpallaDx", 0f, -0.28f, 0f),
        new Snodo("AncaSx", "Bacino", -0.085f, -0.04f, 0f),
        new Snodo("AncaDx", "Bacino", 0.085f, -0.04f, 0f),
        new Snodo("GinocchioSx", "AncaSx", 0f, -0.42f, 0f),
        new Snodo("GinocchioDx", "AncaDx", 0f, -0.42f, 0f)
    };

    public static List<Parte> Parti()
    {
        List<Parte> p = new List<Parte>();

        // Tronco
        Aggiungi(p, "Bacino", "Bacino", "pantaloni", new float[,] {
            { -0.13f, 0.04f, 0.05f, 0f }, { -0.11f, 0.09f, 0.08f, 0f }, { -0.03f, 0.158f, 0.102f, 0f }, { 0.05f, 0.148f, 0.105f, 0f }, { 0.07f, 0.1f, 0.07f, 0f } });
        Aggiungi(p, "Busto", "Busto", "maglia", new float[,] {
            { -0.125f, 0.14f, 0.1f, 0f }, { -0.115f, 0.186f, 0.138f, 0f }, { -0.04f, 0.176f, 0.128f, 0f }, { 0.08f, 0.15f, 0.108f, 0.004f }, { 0.22f, 0.166f, 0.118f, 0.008f },
            { 0.34f, 0.182f, 0.12f, 0.006f }, { 0.41f, 0.188f, 0.104f, 0f }, { 0.455f, 0.15f, 0.086f, -0.004f }, { 0.495f, 0.075f, 0.068f, -0.004f }, { 0.505f, 0.05f, 0.05f, -0.004f } });

        foreach (string lato in new[] { "Sx", "Dx" })
        {
            // Braccia
            Aggiungi(p, "Manica" + lato, "Spalla" + lato, "maglia", new float[,] {
                { -0.295f, 0.036f, 0.038f, 0f }, { -0.28f, 0.047f, 0.05f, 0f }, { -0.14f, 0.052f, 0.056f, 0f }, { -0.04f, 0.055f, 0.062f, 0f }, { 0.005f, 0.045f, 0.054f, 0f }, { 0.03f, 0.024f, 0.032f, 0f }, { 0.037f, 0.008f, 0.01f, 0f } });
            Aggiungi(p, "Avambraccio" + lato, "Gomito" + lato, "avambraccio", new float[,] {
                { -0.235f, 0.02f, 0.022f, 0f }, { -0.225f, 0.03f, 0.033f, 0f }, { -0.09f, 0.041f, 0.043f, 0f }, { 0f, 0.041f, 0.043f, 0f }, { 0.035f, 0.02f, 0.022f, 0f } });
            Aggiungi(p, "Mano" + lato, "Gomito" + lato, "pelle", new float[,] {
                { -0.395f, 0.008f, 0.014f, 0.012f }, { -0.38f, 0.017f, 0.032f, 0.01f }, { -0.31f, 0.021f, 0.043f, 0.004f }, { -0.26f, 0.022f, 0.036f, 0f }, { -0.215f, 0.022f, 0.026f, 0f } });

            // Gambe
            Aggiungi(p, "Coscia" + lato, "Anca" + lato, "pantaloni", new float[,] {
                { -0.44f, 0.045f, 0.05f, 0f }, { -0.42f, 0.06f, 0.066f, 0f }, { -0.2f, 0.074f, 0.082f, 0f }, { -0.04f, 0.08f, 0.095f, -0.002f }, { 0.01f, 0.06f, 0.075f, 0f }, { 0.03f, 0.03f, 0.04f, 0f } });
            Aggiungi(p, "Polpaccio" + lato, "Ginocchio" + lato, "pantaloni", new float[,] {
                { -0.4f, 0.05f, 0.058f, -0.004f }, { -0.385f, 0.056f, 0.064f, -0.004f }, { -0.14f, 0.06f, 0.068f, -0.01f }, { 0f, 0.059f, 0.065f, 0f }, { 0.045f, 0.03f, 0.035f, 0f } });
            Aggiungi(p, "Scarpa" + lato, "Ginocchio" + lato, "scarpe", new float[,] {
                { -0.46f, 0.044f, 0.122f, 0.05f }, { -0.45f, 0.052f, 0.132f, 0.05f }, { -0.425f, 0.052f, 0.128f, 0.048f }, { -0.4f, 0.046f, 0.095f, 0.022f }, { -0.365f, 0.04f, 0.052f, -0.004f } });
        }

        // Testa
        Aggiungi(p, "Collo", "Testa", "pelle", new float[,] {
            { -0.04f, 0.06f, 0.058f, -0.004f }, { 0.02f, 0.05f, 0.052f, 0f }, { 0.1f, 0.048f, 0.05f, 0f } });
        Aggiungi(p, "Viso", "Testa", "pelle", new float[,] {
            { 0.05f, 0.016f, 0.018f, 0.045f }, { 0.058f, 0.032f, 0.036f, 0.038f }, { 0.085f, 0.053f, 0.066f, 0.02f }, { 0.13f, 0.067f, 0.086f, 0.008f },
            { 0.18f, 0.074f, 0.093f, 0.002f }, { 0.225f, 0.076f, 0.096f, 0f }, { 0.27f, 0.066f, 0.086f, -0.003f }, { 0.3f, 0.043f, 0.058f, -0.005f }, { 0.312f, 0.012f, 0.016f, -0.005f } });
        Aggiungi(p, "Naso", "Testa", "pelle", new float[,] {
            { 0.128f, 0.008f, 0.008f, 0.092f }, { 0.136f, 0.015f, 0.018f, 0.096f }, { 0.155f, 0.01f, 0.015f, 0.094f }, { 0.185f, 0.007f, 0.01f, 0.089f }, { 0.195f, 0.003f, 0.004f, 0.088f } });
        Aggiungi(p, "Bocca", "Testa", "bocca", Uovo(0.024f, 0.0055f, 0.008f), 0f, 0.105f, 0.086f);

        foreach (float s in new[] { -1f, 1f })
        {
            string lato = s < 0f ? "Sx" : "Dx";
            Aggiungi(p, "Orecchio" + lato, "Testa", "pelle", Uovo(0.01f, 0.03f, 0.018f), s * 0.076f, 0.165f, -0.004f);
            Aggiungi(p, "Occhio" + lato, "Testa", "occhi", Uovo(0.0145f, 0.0085f, 0.008f), s * 0.03f, 0.18f, 0.083f);
            Aggiungi(p, "Pupilla" + lato, "Testa", "pupille", Uovo(0.0065f, 0.0072f, 0.005f), s * 0.03f, 0.18f, 0.0885f);
            Aggiungi(p, "Sopracciglio" + lato, "Testa", "capelli", Uovo(0.019f, 0.004f, 0.006f), s * 0.031f, 0.203f, 0.086f);
        }

        // Acconciature: durante il gioco ne resta accesa una sola
        Aggiungi(p, "Corti", "Testa", "capelli", new float[,] {
            { 0.13f, 0.05f, 0.03f, -0.058f }, { 0.15f, 0.073f, 0.052f, -0.05f }, { 0.2f, 0.082f, 0.076f, -0.03f }, { 0.24f, 0.083f, 0.094f, -0.013f },
            { 0.265f, 0.08f, 0.102f, -0.002f }, { 0.3f, 0.064f, 0.084f, -0.002f }, { 0.325f, 0.036f, 0.05f, -0.004f }, { 0.333f, 0.01f, 0.014f, -0.004f } });
        Aggiungi(p, "Lunghi", "Testa", "capelli", new float[,] {
            { -0.075f, 0.05f, 0.012f, -0.085f }, { -0.06f, 0.075f, 0.024f, -0.085f }, { 0.03f, 0.084f, 0.036f, -0.078f }, { 0.13f, 0.086f, 0.055f, -0.05f }, { 0.2f, 0.087f, 0.08f, -0.03f },
            { 0.24f, 0.087f, 0.098f, -0.012f }, { 0.265f, 0.083f, 0.105f, -0.002f }, { 0.3f, 0.066f, 0.087f, -0.002f }, { 0.327f, 0.037f, 0.052f, -0.004f }, { 0.336f, 0.01f, 0.014f, -0.004f } });
        Aggiungi(p, "Berretto", "Testa", "maglia", new float[,] {
            { 0.222f, 0.078f, 0.098f, -0.001f }, { 0.228f, 0.084f, 0.105f, -0.001f }, { 0.265f, 0.083f, 0.103f, -0.003f }, { 0.305f, 0.068f, 0.085f, -0.006f }, { 0.33f, 0.038f, 0.05f, -0.006f }, { 0.337f, 0.01f, 0.012f, -0.006f } });
        Aggiungi(p, "Visiera", "Berretto", "maglia", new float[,] {
            { 0.224f, 0.055f, 0.055f, 0.115f }, { 0.228f, 0.066f, 0.066f, 0.112f }, { 0.235f, 0.066f, 0.064f, 0.11f }, { 0.239f, 0.054f, 0.052f, 0.108f } });
        Aggiungi(p, "Nuca", "Berretto", "capelli", new float[,] {
            { 0.13f, 0.05f, 0.03f, -0.056f }, { 0.15f, 0.072f, 0.05f, -0.048f }, { 0.2f, 0.081f, 0.074f, -0.028f }, { 0.235f, 0.081f, 0.09f, -0.012f }, { 0.25f, 0.06f, 0.07f, -0.01f } });
        Aggiungi(p, "Barba", "Testa", "capelli", new float[,] {
            { 0.04f, 0.016f, 0.018f, 0.048f }, { 0.05f, 0.037f, 0.04f, 0.04f }, { 0.075f, 0.055f, 0.068f, 0.022f }, { 0.092f, 0.062f, 0.075f, 0.014f }, { 0.12f, 0.069f, 0.07f, 0f }, { 0.16f, 0.074f, 0.04f, -0.004f }, { 0.17f, 0.06f, 0.02f, -0.004f } });
        return p;
    }

    private static void Aggiungi(List<Parte> lista, string nome, string snodo, string colore, float[,] anelli, float x = 0f, float y = 0f, float z = 0f)
    {
        lista.Add(new Parte { nome = nome, snodo = snodo, colore = colore, anelli = anelli, posizione = new Vector3(x, y, z) });
    }

    /// <summary>Anelli di un ellissoide centrato sull'origine.</summary>
    private static float[,] Uovo(float x, float y, float z)
    {
        const int n = 7;
        float[,] anelli = new float[n, 4];
        for (int i = 0; i < n; i++)
        {
            float angolo = Mathf.PI * (i + 0.15f) / (n - 0.7f);
            anelli[i, 0] = -Mathf.Cos(angolo) * y;
            anelli[i, 1] = Mathf.Sin(angolo) * x;
            anelli[i, 2] = Mathf.Sin(angolo) * z;
        }
        return anelli;
    }

    /// <summary>Unisce gli anelli in una superficie liscia e chiusa.</summary>
    public static void CreaSuperficie(float[,] anelli, List<Vector3> vertici, List<int> triangoli)
    {
        const int lati = 20;
        const int passi = 4; // Anelli intermedi, per curve più morbide

        int chiave = anelli.GetLength(0);
        int totale = (chiave - 1) * passi + 1;
        for (int a = 0; a < totale; a++)
        {
            int k = Mathf.Min(a / passi, chiave - 2);
            float t = (a - k * passi) / (float)passi;
            float y = Interpola(anelli, k, t, 0);
            float rx = Mathf.Max(0.001f, Interpola(anelli, k, t, 1));
            float rz = Mathf.Max(0.001f, Interpola(anelli, k, t, 2));
            float dz = Interpola(anelli, k, t, 3);

            for (int l = 0; l < lati; l++)
            {
                float angolo = Mathf.PI * 2f * l / lati;
                vertici.Add(new Vector3(Mathf.Cos(angolo) * rx, y, Mathf.Sin(angolo) * rz + dz));
            }
        }

        for (int a = 0; a < totale - 1; a++)
        {
            for (int l = 0; l < lati; l++)
            {
                int qui = a * lati + l;
                int accanto = a * lati + (l + 1) % lati;
                triangoli.AddRange(new[] { qui, qui + lati, accanto, accanto, qui + lati, accanto + lati });
            }
        }

        // Chiude sotto e sopra
        int ultimo = chiave - 1;
        int sotto = vertici.Count;
        vertici.Add(new Vector3(0f, anelli[0, 0], anelli[0, 3]));
        vertici.Add(new Vector3(0f, anelli[ultimo, 0], anelli[ultimo, 3]));
        int inizioCima = (totale - 1) * lati;
        for (int l = 0; l < lati; l++)
        {
            int dopo = (l + 1) % lati;
            triangoli.AddRange(new[] { sotto, l, dopo, sotto + 1, inizioCima + dopo, inizioCima + l });
        }
    }

    // Curva di Hermite con pendenze limitate: passa per ogni anello senza creare gobbe
    private static float Interpola(float[,] v, int k, float t, int c)
    {
        int n = v.GetLength(0);
        float a = v[k, c], b = v[k + 1, c];
        float centrale = b - a;
        float prima = k > 0 ? Pendenza(a - v[k - 1, c], centrale) : centrale;
        float dopo = k + 2 < n ? Pendenza(centrale, v[k + 2, c] - b) : centrale;
        float t2 = t * t, t3 = t2 * t;
        return (2f * t3 - 3f * t2 + 1f) * a + (t3 - 2f * t2 + t) * prima + (3f * t2 - 2f * t3) * b + (t3 - t2) * dopo;
    }

    private static float Pendenza(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
}
