using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Forme di bibite, pizza, patatine e dei mobili per prepararle. Stesse regole di ModelloArredi:
/// metri, origine a terra, lato frontale verso -Z. Nelle pietanze la "tinta" è ciò che cuoce.
/// </summary>
public static class ModelloPiatti
{
    private static Color[] Tinte(params Color[] c) => c;

    // ---------- Pietanze: origine al centro ----------

    public static ModelloArredi.Scheda Bibita(string colore = "Lattina")
    {
        return new ModelloArredi.Scheda()
            .Cilindro(colore, 0f, 0f, 0f, 0.066f, 0.104f, 0.066f)
            .Cilindro("Acciaio", 0f, 0.055f, 0f, 0.058f, 0.008f, 0.058f)
            .Cilindro("Acciaio", 0f, -0.055f, 0f, 0.058f, 0.008f, 0.058f)
            .Cilindro("Carta", 0f, 0.005f, 0f, 0.0668f, 0.026f, 0.0668f);
    }

    public static ModelloArredi.Scheda Pizza()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cilindro("tinta", 0f, 0f, 0f, 0.32f, 0.022f, 0.32f)
            .Cilindro("Sugo", 0f, 0.0085f, 0f, 0.27f, 0.008f, 0.27f);
        // Mozzarella e kebab sparsi, sempre uguali
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, r = 0.028f + 0.0095f * i;
            s.Cilindro("tinta", Mathf.Cos(a) * r, 0.013f, Mathf.Sin(a) * r, 0.052f, 0.006f, 0.046f);
        }
        for (int i = 0; i < 7; i++)
        {
            float a = i * 2.4f + 1.1f, r = 0.02f + 0.014f * i;
            s.Cubo("Carne pizza", Mathf.Cos(a) * r, 0.018f, Mathf.Sin(a) * r, 0.04f, 0.008f, 0.014f, true, 0f, 6f);
        }
        return s;
    }

    public static ModelloArredi.Scheda Patatine()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda()
            .Cubo("Rosso", 0f, -0.025f, 0f, 0.1f, 0.09f, 0.055f)
            .Cubo("Carta", 0f, -0.02f, -0.0285f, 0.05f, 0.04f, 0.002f);
        for (int i = 0; i < 14; i++)
        {
            float x = -0.042f + (i % 7) * 0.014f;
            float z = i < 7 ? -0.012f : 0.012f;
            float alto = 0.05f + 0.018f * ((i * 5) % 4) / 3f;
            s.Cubo("tinta", x, 0.02f + alto / 2f, z, 0.0095f, alto, 0.0095f, true, ((i * 3) % 5 - 2) * 4f, ((i * 7) % 5 - 2) * 4f);
        }
        return s;
    }

    /// <summary>Vassoio in acciaio per la carne, con i bordi rialzati e due manici.</summary>
    public static ModelloArredi.Scheda PiattoMetallo()
    {
        return new ModelloArredi.Scheda()
            .Cubo("Acciaio", 0f, -0.012f, 0f, 0.32f, 0.006f, 0.2f)
            .Cubo("Acciaio", -0.16f, 0.004f, 0f, 0.006f, 0.034f, 0.2f)
            .Cubo("Acciaio", 0.16f, 0.004f, 0f, 0.006f, 0.034f, 0.2f)
            .Cubo("Acciaio", 0f, 0.004f, -0.1f, 0.32f, 0.034f, 0.006f)
            .Cubo("Acciaio", 0f, 0.004f, 0.1f, 0.32f, 0.034f, 0.006f)
            .Cubo("Metallo", -0.172f, 0.018f, 0f, 0.026f, 0.007f, 0.1f)
            .Cubo("Metallo", 0.172f, 0.018f, 0f, 0.026f, 0.007f, 0.1f);
    }

    /// <summary>Affettatrice elettrica da kebab: origine sull'impugnatura, lama 12 cm più avanti (+Z).</summary>
    public static ModelloArredi.Scheda Affettatrice()
    {
        return new ModelloArredi.Scheda()
            .Cilindro("Telaio", 0f, -0.03f, 0f, 0.036f, 0.13f, 0.04f, false, 12f)
            .Cilindro("Rosso", 0f, 0.045f, 0.03f, 0.056f, 0.12f, 0.056f, false, 90f)
            .Cilindro("Metallo", 0f, 0.045f, 0.095f, 0.03f, 0.03f, 0.03f, false, 90f)
            .Cilindro("Acciaio", 0f, 0.045f, 0.112f, 0.115f, 0.004f, 0.115f, false, 90f)
            .Cilindro("Telaio", 0f, 0.045f, 0.117f, 0.03f, 0.008f, 0.03f, false, 90f)
            .Cubo("Telaio", 0f, 0.1f, 0.104f, 0.08f, 0.02f, 0.02f, false)
            .Cubo("Telaio", 0f, 0.005f, 0.026f, 0.012f, 0.02f, 0.014f, false);
    }

    // ---------- Mobili ----------

    public static ModelloArredi.Scheda FrigoBibite()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda { codice = "frigo_bibite", nome = "Frigo bibite", prezzo = 18000,
                colori = Tinte(new Color(0.72f, 0.14f, 0.12f), new Color(0.16f, 0.3f, 0.52f), new Color(0.15f, 0.15f, 0.17f), new Color(0.9f, 0.9f, 0.88f)) }
            .Cubo("tinta", 0f, 0.09f, 0f, 0.7f, 0.18f, 0.62f)
            .Cubo("tinta", 0f, 1.84f, 0f, 0.7f, 0.22f, 0.62f)
            .Cubo("tinta", -0.33f, 0.955f, 0f, 0.04f, 1.55f, 0.62f)
            .Cubo("tinta", 0.33f, 0.955f, 0f, 0.04f, 1.55f, 0.62f)
            .Cubo("tinta", 0f, 0.955f, 0.29f, 0.62f, 1.55f, 0.04f)
            .Cubo("Interno frigo", 0f, 0.955f, 0.265f, 0.62f, 1.55f, 0.01f, false)
            .Cubo("Vetro", 0f, 0.955f, -0.295f, 0.62f, 1.55f, 0.015f)
            .Cubo("Telaio", 0.29f, 0.955f, -0.315f, 0.025f, 0.5f, 0.03f, false)
            .Cubo("Carta", 0f, 1.84f, -0.313f, 0.56f, 0.13f, 0.006f, false)
            .Cubo("Rosso", 0f, 1.84f, -0.317f, 0.4f, 0.05f, 0.004f, false);
        foreach (float y in AltezzeRipiani) s.Cubo("Acciaio", 0f, y, 0f, 0.62f, 0.015f, 0.5f, false);
        return s;
    }

    public static readonly float[] AltezzeRipiani = { 0.2f, 0.58f, 0.96f, 1.34f };

    /// <summary>Lattine di un ripiano, tre file da sei.</summary>
    public static ModelloArredi.Scheda RipianoBibite(int ripiano)
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda();
        for (int x = 0; x < 6; x++)
        {
            for (int z = 0; z < 3; z++)
            {
                float px = -0.25f + x * 0.1f, pz = -0.18f + z * 0.14f, y = AltezzeRipiani[ripiano] + 0.068f;
                s.Cilindro(ripiano % 2 == 0 ? "Lattina" : "Lattina blu", px, y, pz, 0.066f, 0.104f, 0.066f, false)
                    .Cilindro("Acciaio", px, y + 0.055f, pz, 0.058f, 0.008f, 0.058f, false);
            }
        }
        return s;
    }

    /// <summary>A pozzetto, con due scomparti: pizze a sinistra e patatine a destra.</summary>
    public static ModelloArredi.Scheda Congelatore()
    {
        return new ModelloArredi.Scheda { codice = "congelatore", nome = "Congelatore", prezzo = 22000,
                colori = Tinte(new Color(0.9f, 0.92f, 0.93f), new Color(0.16f, 0.3f, 0.52f), new Color(0.72f, 0.14f, 0.12f)) }
            .Cubo("tinta", 0f, 0.28f, 0f, 1.3f, 0.44f, 0.7f)
            .Cubo("tinta", 0f, 0.68f, -0.33f, 1.3f, 0.36f, 0.04f)
            .Cubo("tinta", 0f, 0.68f, 0.33f, 1.3f, 0.36f, 0.04f)
            .Cubo("tinta", -0.63f, 0.68f, 0f, 0.04f, 0.36f, 0.62f)
            .Cubo("tinta", 0.63f, 0.68f, 0f, 0.04f, 0.36f, 0.62f)
            .Cubo("Interno frigo", 0f, 0.505f, 0f, 1.22f, 0.01f, 0.62f, false)
            .Cubo("Interno frigo", 0f, 0.68f, 0f, 0.02f, 0.34f, 0.62f, false)
            .Cubo("Telaio", 0f, 0.03f, 0f, 1.2f, 0.06f, 0.6f, false)
            .Cubo("Vetro", 0f, 0.862f, 0f, 1.26f, 0.012f, 0.66f)
            .Cubo("Acciaio", 0f, 0.87f, 0f, 0.04f, 0.02f, 0.68f, false)
            .Cubo("Acciaio", 0f, 0.87f, -0.34f, 1.3f, 0.03f, 0.03f, false)
            .Cubo("Acciaio", 0f, 0.87f, 0.34f, 1.3f, 0.03f, 0.03f, false)
            .Cubo("Telaio", 0.45f, 0.2f, -0.353f, 0.24f, 0.12f, 0.006f, false);
    }

    /// <summary>Quattro pizze in pila per ogni livello.</summary>
    public static ModelloArredi.Scheda LivelloPizze(int livello)
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda();
        for (int i = 0; i < 2; i++)
        {
            float y = 0.53f + livello * 0.09f + i * 0.042f;
            foreach (float z in new[] { -0.15f, 0.15f })
            {
                s.Cilindro("Carta", -0.32f + i * 0.02f, y, z, 0.29f, 0.024f, 0.29f, false)
                    .Cilindro("Sugo", -0.32f + i * 0.02f, y + 0.012f, z, 0.24f, 0.006f, 0.24f, false);
            }
        }
        return s;
    }

    public static ModelloArredi.Scheda LivelloPatatine(int livello)
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda();
        for (int i = 0; i < 6; i++)
        {
            float x = 0.13f + (i % 3) * 0.18f, z = i < 3 ? -0.15f : 0.15f, y = 0.55f + livello * 0.09f;
            s.Cubo("Rosso", x, y, z, 0.15f, 0.08f, 0.24f, false).Cubo("Fiamma", x, y + 0.041f, z, 0.1f, 0.004f, 0.14f, false);
        }
        return s;
    }

    public static ModelloArredi.Scheda FornoElettrico()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda { codice = "forno_elettrico", nome = "Forno elettrico", prezzo = 35000,
                colori = Tinte(new Color(0.62f, 0.64f, 0.66f), new Color(0.72f, 0.14f, 0.12f), new Color(0.15f, 0.15f, 0.17f)) }
            // Tavolo
            .Cubo("Acciaio", 0f, 0.8f, 0f, 0.86f, 0.04f, 0.76f)
            .Cubo("Acciaio", 0f, 0.25f, 0f, 0.8f, 0.03f, 0.7f)
            // Guscio
            .Cubo("tinta", 0f, 0.85f, 0f, 0.8f, 0.06f, 0.7f)
            .Cubo("tinta", 0f, 1.41f, 0f, 0.8f, 0.1f, 0.7f)
            .Cubo("tinta", -0.36f, 1.12f, 0f, 0.08f, 0.5f, 0.7f)
            .Cubo("tinta", 0.32f, 1.12f, 0f, 0.16f, 0.5f, 0.7f)
            .Cubo("tinta", 0f, 1.12f, 0.32f, 0.7f, 0.5f, 0.06f)
            .Cubo("Fuliggine", -0.04f, 1.12f, 0.285f, 0.56f, 0.48f, 0.01f, false)
            // Resistenze, griglie e sportello
            .Cubo("Brace", -0.04f, 1.345f, 0f, 0.5f, 0.012f, 0.02f, false)
            .Cubo("Brace", -0.04f, 1.345f, 0.15f, 0.5f, 0.012f, 0.02f, false)
            .Cubo("Brace", -0.04f, 1.345f, -0.15f, 0.5f, 0.012f, 0.02f, false)
            .Cubo("Metallo", -0.04f, 0.915f, 0f, 0.56f, 0.008f, 0.58f, false)
            .Cubo("Metallo", -0.04f, 1.135f, 0f, 0.56f, 0.008f, 0.58f, false)
            .Cubo("Vetro", -0.04f, 1.12f, -0.34f, 0.56f, 0.48f, 0.012f)
            .Cubo("Acciaio", -0.04f, 1.34f, -0.375f, 0.5f, 0.025f, 0.025f, false)
            .Cubo("Schermo", 0.32f, 1.28f, -0.353f, 0.1f, 0.05f, 0.006f, false);
        foreach (float y in new[] { 0.96f, 1.07f, 1.18f }) s.Cilindro("Telaio", 0.32f, y, -0.36f, 0.05f, 0.025f, 0.05f, false, 90f);
        foreach (float x in new[] { -0.4f, 0.4f })
        {
            foreach (float z in new[] { -0.34f, 0.34f }) s.Cubo("Acciaio", x, 0.39f, z, 0.04f, 0.78f, 0.04f);
        }
        return s;
    }

    public static readonly Vector3[] PostiElettrico = { new Vector3(-0.04f, 0.92f, -0.05f), new Vector3(-0.04f, 1.14f, -0.05f) };

    public static ModelloArredi.Scheda FornoLegna()
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda { codice = "forno_legna", nome = "Forno a legna", prezzo = 90000,
                colori = Tinte(new Color(0.84f, 0.72f, 0.58f), new Color(0.72f, 0.3f, 0.2f), new Color(0.9f, 0.88f, 0.84f)) }
            // Basamento con il vano per la legna
            .Cubo("Mattone", -0.65f, 0.4f, 0f, 0.2f, 0.8f, 1.2f)
            .Cubo("Mattone", 0.65f, 0.4f, 0f, 0.2f, 0.8f, 1.2f)
            .Cubo("Mattone", 0f, 0.4f, 0.5f, 1.1f, 0.8f, 0.2f)
            .Cubo("Fuliggine", 0f, 0.02f, -0.1f, 1.1f, 0.04f, 1f, false)
            .Cubo("Argilla", 0f, 0.86f, -0.03f, 1.6f, 0.12f, 1.3f)
            // Camera
            .Cubo("tinta", -0.57f, 1.12f, 0.03f, 0.26f, 0.4f, 1.1f)
            .Cubo("tinta", 0.57f, 1.12f, 0.03f, 0.26f, 0.4f, 1.1f)
            .Cubo("tinta", 0f, 1.12f, 0.49f, 0.9f, 0.4f, 0.18f)
            .Cubo("tinta", 0f, 1.45f, 0.03f, 1.4f, 0.28f, 1.1f)
            .Sfera("tinta", 0f, 1.56f, 0.03f, 1.38f, 0.46f, 1.08f)
            .Cubo("Fuliggine", 0f, 1.12f, 0.395f, 0.88f, 0.38f, 0.01f, false)
            .Cubo("Fuliggine", -0.435f, 1.12f, 0.03f, 0.01f, 0.38f, 0.9f, false)
            .Cubo("Fuliggine", 0.435f, 1.12f, 0.03f, 0.01f, 0.38f, 0.9f, false)
            .Cubo("Fuliggine", 0f, 1.305f, 0.03f, 0.88f, 0.01f, 0.9f, false)
            // Bocca in mattoni e canna fumaria
            .Cubo("Mattone", -0.49f, 1.11f, -0.54f, 0.12f, 0.38f, 0.06f, false)
            .Cubo("Mattone", 0.49f, 1.11f, -0.54f, 0.12f, 0.38f, 0.06f, false)
            .Cubo("Mattone", 0f, 1.35f, -0.54f, 1.1f, 0.1f, 0.06f, false)
            .Cilindro("Telaio", 0f, 2.1f, 0.25f, 0.2f, 0.8f, 0.2f)
            .Cilindro("Telaio", 0f, 2.53f, 0.25f, 0.3f, 0.05f, 0.3f, false);
        return s;
    }

    public static readonly Vector3[] PostiLegna = { new Vector3(-0.24f, 0.92f, -0.3f), new Vector3(0.14f, 0.92f, -0.3f), new Vector3(-0.24f, 0.92f, 0.06f) };

    /// <summary>In fondo a destra nella camera.</summary>
    public static ModelloArredi.Scheda Fuoco()
    {
        return new ModelloArredi.Scheda()
            .Cilindro("Legno", 0.22f, 0.95f, 0.2f, 0.06f, 0.34f, 0.06f, false, 0f, 90f)
            .Cilindro("Legno", 0.2f, 0.97f, 0.28f, 0.06f, 0.3f, 0.06f, false, 70f, 60f)
            .Sfera("Brace", 0.22f, 0.94f, 0.23f, 0.34f, 0.06f, 0.24f, false)
            .Sfera("Fuoco", 0.16f, 1.05f, 0.24f, 0.13f, 0.24f, 0.11f, false)
            .Sfera("Fuoco", 0.28f, 1.03f, 0.22f, 0.12f, 0.2f, 0.1f, false)
            .Sfera("Fiamma", 0.22f, 1.04f, 0.2f, 0.09f, 0.17f, 0.08f, false);
    }

    /// <summary>Una fila di ceppi nel vano sotto il forno.</summary>
    public static ModelloArredi.Scheda FilaCeppi(int fila)
    {
        ModelloArredi.Scheda s = new ModelloArredi.Scheda();
        for (int i = 0; i < 6; i++)
        {
            float x = -0.44f + i * 0.175f + (fila % 2) * 0.03f, y = 0.12f + fila * 0.145f;
            s.Cilindro("Legno", x, y, -0.08f, 0.14f, 0.8f, 0.14f, false, 90f).Cilindro("Argilla", x, y, -0.482f, 0.11f, 0.006f, 0.11f, false, 90f);
        }
        return s;
    }
}
