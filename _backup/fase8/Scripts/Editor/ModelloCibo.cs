using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Forme del cibo: strisce d'insalata, fette di pomodoro, anelli di cipolla, salsa a zig-zag
/// e bottiglie. Ogni gruppo di triangoli ha il suo materiale. Misure in metri.
/// </summary>
public class ModelloCibo
{
    public readonly List<Vector3> vertici = new List<Vector3>();
    public readonly List<List<int>> gruppi = new List<List<int>>();

    // Posizione del pezzo che si sta aggiungendo
    private Vector3 centro;
    private float giro, beccheggio, rollio;

    private readonly System.Random casuale;

    private ModelloCibo(int quantiGruppi, int seme)
    {
        for (int i = 0; i < quantiGruppi; i++) gruppi.Add(new List<int>());
        casuale = new System.Random(seme);
    }

    private float Caso(float min, float max) => min + (float)casuale.NextDouble() * (max - min);

    private void Metti(float x, float y, float z, float g = 0f, float b = 0f, float r = 0f)
    {
        centro = new Vector3(x, y, z);
        giro = g;
        beccheggio = b;
        rollio = r;
    }

    private int Punto(float x, float y, float z)
    {
        // Rollio attorno a Z, poi beccheggio attorno a X, poi giro attorno a Y
        float c = Mathf.Cos(rollio), s = Mathf.Sin(rollio);
        float x1 = x * c - y * s, y1 = x * s + y * c;
        c = Mathf.Cos(beccheggio);
        s = Mathf.Sin(beccheggio);
        float y2 = y1 * c - z * s, z2 = y1 * s + z * c;
        c = Mathf.Cos(giro);
        s = Mathf.Sin(giro);
        vertici.Add(new Vector3(x1 * c + z2 * s + centro.x, y2 + centro.y, -x1 * s + z2 * c + centro.z));
        return vertici.Count - 1;
    }

    private void Triangolo(int gruppo, int a, int b, int c)
    {
        gruppi[gruppo].Add(a);
        gruppi[gruppo].Add(b);
        gruppi[gruppo].Add(c);
    }

    private void Quadrato(int gruppo, int a, int b, int c, int d)
    {
        Triangolo(gruppo, a, b, c);
        Triangolo(gruppo, a, c, d);
    }

    // ---------- Pezzi ----------

    /// <summary>Striscia arricciata, visibile da entrambi i lati.</summary>
    private void Foglia(int gruppo, float lunga, float larga)
    {
        const int passi = 6;
        float curva = Caso(0.15f, 0.5f), fase = Caso(0f, 6f), onda = Caso(0.002f, 0.005f);

        for (int lato = 0; lato < 2; lato++)
        {
            int inizio = vertici.Count;
            for (int i = 0; i <= passi; i++)
            {
                float t = (float)i / passi - 0.5f;
                float l = larga * (0.55f + 0.45f * Mathf.Cos(t * 2.6f));
                float y = -curva * lunga * t * t * 2f;
                Punto(t * lunga, y + onda * Mathf.Sin(i * 1.9f + fase), -l / 2f);
                Punto(t * lunga, y + onda * Mathf.Sin(i * 1.9f + fase + 2.2f), l / 2f);
            }
            for (int i = 0; i < passi; i++)
            {
                int a = inizio + i * 2;
                if (lato == 0) Quadrato(gruppo, a, a + 1, a + 3, a + 2);
                else Quadrato(gruppo, a, a + 2, a + 3, a + 1);
            }
        }
    }

    private void Disco(int gruppo, float x, float y, float z, float rx, float rz, float angolo, int lati, bool sotto)
    {
        float c = Mathf.Cos(angolo), s = Mathf.Sin(angolo);
        int mezzo = Punto(x, y, z);
        int primo = vertici.Count;
        for (int i = 0; i < lati; i++)
        {
            float a = Mathf.PI * 2f * i / lati;
            float u = Mathf.Cos(a) * rx, v = Mathf.Sin(a) * rz;
            Punto(x + u * c - v * s, y, z + u * s + v * c);
        }
        for (int i = 0; i < lati; i++)
        {
            int q = primo + i, d = primo + (i + 1) % lati;
            if (sotto) Triangolo(gruppo, mezzo, q, d);
            else Triangolo(gruppo, mezzo, d, q);
        }
    }

    /// <summary>Fetta: buccia (0), polpa (1), semi (2).</summary>
    private void Pomodoro(float raggio, float spessore)
    {
        const int lati = 18;
        float m = spessore / 2f;

        // Bordo leggermente bombato
        int primo = vertici.Count;
        for (int i = 0; i < lati; i++)
        {
            float a = Mathf.PI * 2f * i / lati;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            Punto(c * raggio * 0.96f, -m, s * raggio * 0.96f);
            Punto(c * raggio, 0f, s * raggio);
            Punto(c * raggio * 0.96f, m, s * raggio * 0.96f);
        }
        for (int i = 0; i < lati; i++)
        {
            int q = primo + i * 3, d = primo + (i + 1) % lati * 3;
            Quadrato(0, q, q + 1, d + 1, d);
            Quadrato(0, q + 1, q + 2, d + 2, d + 1);
        }

        foreach (int lato in new[] { -1, 1 })
        {
            Disco(0, 0f, lato * m, 0f, raggio * 0.96f, raggio * 0.96f, 0f, lati, lato < 0);
            Disco(1, 0f, lato * (m + 0.0004f), 0f, raggio * 0.85f, raggio * 0.85f, 0f, lati, lato < 0);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.PI * 2f * k / 5f;
                Disco(2, Mathf.Cos(a) * raggio * 0.5f, lato * (m + 0.0008f), Mathf.Sin(a) * raggio * 0.5f, raggio * 0.2f, raggio * 0.13f, a, 8, lato < 0);
            }
        }
    }

    /// <summary>Anello o mezzo anello: bianco (0) con il bordo esterno viola (1).</summary>
    private void Cipolla(float raggio, float apertura)
    {
        const int passi = 14;
        float largo = raggio * 0.2f, alto = 0.0055f;
        int primo = vertici.Count;
        for (int i = 0; i <= passi; i++)
        {
            float a = apertura * i / passi;
            float c = Mathf.Cos(a), s = Mathf.Sin(a) * 0.88f;
            foreach (float r in new[] { raggio, raggio - largo })
            {
                Punto(c * r, -alto / 2f, s * r);
                Punto(c * r, alto / 2f, s * r);
            }
            // Il bordo viola ha vertici suoi, per avere uno spigolo netto
            Punto(c * raggio * 1.01f, -alto / 2f, s * raggio * 1.01f);
            Punto(c * raggio * 1.01f, alto / 2f, s * raggio * 1.01f);
        }
        for (int i = 0; i < passi; i++)
        {
            int q = primo + i * 6, d = q + 6;
            Quadrato(1, q + 4, q + 5, d + 5, d + 4); // Fuori
            Quadrato(0, q + 1, q + 3, d + 3, d + 1); // Sopra
            Quadrato(0, q + 3, q + 2, d + 2, d + 3); // Dentro
            Quadrato(0, q + 2, q, d, d + 2);         // Sotto
        }
        int fine = primo + passi * 6;
        Quadrato(0, primo, primo + 2, primo + 3, primo + 1);
        Quadrato(0, fine, fine + 1, fine + 3, fine + 2);
    }

    private void Tornio(int gruppo, float[,] profilo, int lati)
    {
        int righe = profilo.GetLength(0);
        int primo = vertici.Count;
        for (int r = 0; r < righe; r++)
        {
            for (int i = 0; i < lati; i++)
            {
                float a = Mathf.PI * 2f * i / lati;
                Punto(Mathf.Cos(a) * profilo[r, 0], profilo[r, 1], Mathf.Sin(a) * profilo[r, 0]);
            }
        }
        for (int r = 0; r < righe - 1; r++)
        {
            for (int i = 0; i < lati; i++)
            {
                int q = primo + r * lati + i, d = primo + r * lati + (i + 1) % lati;
                Quadrato(gruppo, q, q + lati, d + lati, d);
            }
        }
    }

    // ---------- Modelli finiti ----------

    /// <summary>
    /// Uno strato di ingredienti che riempie una vaschetta. L'origine è al bordo superiore:
    /// fondo è la profondità dello strato, cupola quanto il mucchio è più alto al centro.
    /// </summary>
    public static ModelloCibo Mucchio(string tipo, float largo, float profondo, float fondo, float cupola, int seme)
    {
        // L'ultimo gruppo è il riempimento sotto i pezzi, che nasconde il fondo della vaschetta
        int gruppiPezzi = tipo == "pomodoro" ? 3 : 2;
        ModelloCibo m = new ModelloCibo(gruppiPezzi + 1, seme);
        float mx = largo / 2f, mz = profondo / 2f;

        m.Metti(0f, 0f, 0f);
        m.Riempimento(gruppiPezzi, mx, mz, fondo - 0.018f, cupola);

        int quanti = tipo == "insalata" ? 190 : tipo == "pomodoro" ? 62 : 150;
        float margine = tipo == "pomodoro" ? 0.034f : 0.024f;
        for (int i = 0; i < quanti; i++)
        {
            float u = m.Caso(-1f, 1f), v = m.Caso(-1f, 1f);
            float y = fondo + cupola * (1f - u * u) * (1f - v * v) + m.Caso(-0.012f, 0.008f);
            float x = u * (mx - margine), z = v * (mz - margine);
            float g = m.Caso(0f, 6.28f);

            if (tipo == "insalata")
            {
                m.Metti(x, y, z, g, m.Caso(-0.6f, 0.6f), m.Caso(-0.5f, 0.5f));
                m.Foglia(i % 5 < 3 ? 0 : 1, m.Caso(0.045f, 0.08f), m.Caso(0.010f, 0.019f));
            }
            else if (tipo == "pomodoro")
            {
                m.Metti(x, y, z, g, m.Caso(0.1f, 0.55f), m.Caso(-0.25f, 0.25f));
                m.Pomodoro(m.Caso(0.029f, 0.036f), 0.007f);
            }
            else
            {
                m.Metti(x, y, z, g, m.Caso(-0.5f, 0.5f), m.Caso(-0.5f, 0.5f));
                m.Cipolla(m.Caso(0.016f, 0.036f), m.Caso(2.6f, 6.1f));
            }
        }
        return m;
    }

    private void Riempimento(int gruppo, float mx, float mz, float fondo, float cupola)
    {
        const int n = 8;
        int primo = vertici.Count;
        for (int i = 0; i <= n; i++)
        {
            for (int j = 0; j <= n; j++)
            {
                float u = 2f * i / n - 1f, v = 2f * j / n - 1f;
                Punto(u * mx, fondo + cupola * (1f - u * u) * (1f - v * v), v * mz);
            }
        }
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                int a = primo + i * (n + 1) + j;
                Quadrato(gruppo, a, a + 1, a + n + 2, a + n + 1);
            }
        }
    }

    /// <summary>Un pezzo solo, da mettere sulla piadina.</summary>
    public static ModelloCibo Pezzo(string tipo)
    {
        ModelloCibo m = new ModelloCibo(tipo == "pomodoro" ? 3 : 2, 5);
        if (tipo == "insalata")
        {
            // Un ciuffetto di quattro strisce
            for (int i = 0; i < 4; i++)
            {
                m.Metti(m.Caso(-0.015f, 0.015f), 0.004f + i * 0.003f, m.Caso(-0.015f, 0.015f), m.Caso(0f, 6.28f), m.Caso(-0.3f, 0.3f), m.Caso(-0.3f, 0.3f));
                m.Foglia(i % 2, m.Caso(0.05f, 0.075f), m.Caso(0.011f, 0.018f));
            }
        }
        else if (tipo == "pomodoro") m.Pomodoro(0.032f, 0.006f);
        else m.Cipolla(0.025f, 4.4f);
        return m;
    }

    /// <summary>Striscia di salsa a zig-zag su tutta la piadina.</summary>
    public static ModelloCibo Salsa()
    {
        ModelloCibo m = new ModelloCibo(1, 9);
        const int passi = 90, lati = 6;
        const float raggio = 0.006f;
        for (int i = 0; i <= passi; i++)
        {
            float t = (float)i / passi;
            float x = (t - 0.5f) * 0.32f;
            float ampio = 0.095f * Mathf.Sin(Mathf.PI * (0.12f + 0.76f * t));
            float z = ampio * Mathf.Sin(t * 34f);

            // Sezione messa di traverso alla direzione del tratto
            float dx = 0.32f, dz = ampio * 34f * Mathf.Cos(t * 34f);
            float l = Mathf.Sqrt(dx * dx + dz * dz);
            float r = i == 0 || i == passi ? 0.0005f : raggio * (0.85f + 0.15f * Mathf.Sin(t * 80f));
            for (int k = 0; k < lati; k++)
            {
                float a = Mathf.PI * 2f * k / lati;
                m.Punto(x - dz / l * Mathf.Cos(a) * r, r * 0.6f + Mathf.Sin(a) * r * 0.7f, z + dx / l * Mathf.Cos(a) * r);
            }
        }
        for (int i = 0; i < passi; i++)
        {
            for (int k = 0; k < lati; k++)
            {
                int q = i * lati + k, d = i * lati + (k + 1) % lati;
                m.Quadrato(0, q, q + lati, d + lati, d);
            }
        }
        return m;
    }

    /// <summary>Bottiglia da salsa alta 24 cm: corpo (0), tappo (1), etichetta (2).</summary>
    public static ModelloCibo Bottiglia()
    {
        ModelloCibo m = new ModelloCibo(3, 1);
        m.Tornio(0, new float[,] { { 0.001f, 0f }, { 0.036f, 0f }, { 0.04f, 0.005f }, { 0.04f, 0.125f }, { 0.037f, 0.14f }, { 0.027f, 0.155f }, { 0.025f, 0.16f } }, 24);
        m.Tornio(1, new float[,] { { 0.028f, 0.157f }, { 0.028f, 0.173f }, { 0.021f, 0.178f }, { 0.01f, 0.205f }, { 0.005f, 0.236f }, { 0.0005f, 0.238f } }, 24);
        m.Tornio(2, new float[,] { { 0.0405f, 0.04f }, { 0.0405f, 0.1f } }, 24);
        return m;
    }
}
