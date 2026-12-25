using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Forme e listino degli arredi. Misure in metri, origine a terra (o sul punto di
/// appoggio), lato frontale verso -Z. Per aggiungere un mobile basta una voce qui.
/// </summary>
public static class ModelloArredi
{
    public enum Forma { Cubo, Cilindro, Sfera }

    public struct Pezzo
    {
        public Forma forma;
        public string materiale; // "tinta" = cambia colore con il tasto C
        public Vector3 posizione, misura, rotazione;
        public bool solido;
    }

    public class Scheda
    {
        public string codice, nome;
        public int prezzo; // centesimi
        public SuperficieArredo superficie = SuperficieArredo.Pavimento;
        public bool piano;
        public float luce; // 0 = nessuna, altrimenti altezza della lampadina
        public Color[] colori;
        public List<Pezzo> pezzi = new List<Pezzo>();

        // misura è sempre l'ingombro reale, anche per cilindri e sfere
        public Scheda Cubo(string m, float x, float y, float z, float lx, float ly, float lz, bool solido = true, float rx = 0f, float rz = 0f)
            => Aggiungi(Forma.Cubo, m, x, y, z, lx, ly, lz, solido, rx, rz);
        public Scheda Cilindro(string m, float x, float y, float z, float lx, float ly, float lz, bool solido = true, float rx = 0f, float rz = 0f)
            => Aggiungi(Forma.Cilindro, m, x, y, z, lx, ly, lz, solido, rx, rz);
        public Scheda Sfera(string m, float x, float y, float z, float lx, float ly, float lz, bool solido = true)
            => Aggiungi(Forma.Sfera, m, x, y, z, lx, ly, lz, solido, 0f, 0f);

        private Scheda Aggiungi(Forma f, string m, float x, float y, float z, float lx, float ly, float lz, bool solido, float rx, float rz)
        {
            pezzi.Add(new Pezzo { forma = f, materiale = m, posizione = new Vector3(x, y, z), misura = new Vector3(lx, ly, lz), rotazione = new Vector3(rx, 0f, rz), solido = solido });
            return this;
        }
    }

    private static readonly Color[] legni =
    {
        new Color(0.55f, 0.37f, 0.22f), new Color(0.78f, 0.60f, 0.40f), new Color(0.28f, 0.18f, 0.12f), new Color(0.92f, 0.90f, 0.86f), new Color(0.13f, 0.14f, 0.15f)
    };

    private static readonly Color[] vivaci =
    {
        new Color(0.72f, 0.14f, 0.12f), new Color(0.13f, 0.40f, 0.28f), new Color(0.16f, 0.30f, 0.52f), new Color(0.88f, 0.62f, 0.14f), new Color(0.92f, 0.90f, 0.86f), new Color(0.15f, 0.15f, 0.17f)
    };

    public static List<Scheda> Schede()
    {
        List<Scheda> s = new List<Scheda>();

        s.Add(new Scheda { codice = "bancone", nome = "Bancone", prezzo = 12000, piano = true, colori = vivaci }
            .Cubo("tinta", 0f, 0.47f, 0.02f, 1.5f, 0.94f, 0.7f)
            .Cubo("Telaio", 0f, 0.05f, 0f, 1.46f, 0.1f, 0.7f, false)
            .Cubo("Metallo", 0f, 0.97f, 0f, 1.54f, 0.06f, 0.8f));

        s.Add(new Scheda { codice = "frigorifero", nome = "Frigorifero", prezzo = 20000, colori = new[] { new Color(0.85f, 0.87f, 0.88f), new Color(0.72f, 0.14f, 0.12f), new Color(0.16f, 0.17f, 0.19f) } }
            .Cubo("tinta", 0f, 0.95f, 0.03f, 0.75f, 1.9f, 0.64f)
            .Cubo("tinta", 0f, 0.66f, -0.31f, 0.71f, 1.12f, 0.04f, false)
            .Cubo("tinta", 0f, 1.56f, -0.31f, 0.71f, 0.62f, 0.04f, false)
            .Cubo("Metallo", -0.29f, 0.9f, -0.36f, 0.03f, 0.4f, 0.05f, false)
            .Cubo("Metallo", -0.29f, 1.45f, -0.36f, 0.03f, 0.25f, 0.05f, false));

        s.Add(new Scheda { codice = "cassa", nome = "Registratore di cassa", prezzo = 9000, superficie = SuperficieArredo.Piano, colori = new[] { new Color(0.16f, 0.17f, 0.19f), new Color(0.85f, 0.85f, 0.83f), new Color(0.72f, 0.14f, 0.12f) } }
            .Cubo("tinta", 0f, 0.05f, 0f, 0.38f, 0.1f, 0.38f)
            .Cubo("tinta", 0f, 0.14f, 0.05f, 0.34f, 0.1f, 0.24f, false, -14f)
            .Cubo("Metallo", 0f, 0.05f, -0.195f, 0.1f, 0.02f, 0.02f, false)
            .Cubo("Telaio", 0f, 0.3f, 0.12f, 0.28f, 0.2f, 0.03f, true, -12f)
            .Cubo("Schermo", 0f, 0.302f, 0.102f, 0.25f, 0.17f, 0.005f, false, -12f));

        s.Add(new Scheda { codice = "tavolo", nome = "Tavolo", prezzo = 4500, piano = true, colori = legni }
            .Cubo("tinta", 0f, 0.735f, 0f, 0.8f, 0.04f, 0.8f)
            .Cilindro("Telaio", 0f, 0.37f, 0f, 0.07f, 0.7f, 0.07f)
            .Cilindro("Telaio", 0f, 0.015f, 0f, 0.46f, 0.03f, 0.46f));

        s.Add(new Scheda { codice = "sedia", nome = "Sedia", prezzo = 1800, colori = legni }
            .Cubo("tinta", 0f, 0.45f, 0f, 0.42f, 0.04f, 0.42f)
            .Cubo("tinta", 0f, 0.76f, 0.2f, 0.4f, 0.22f, 0.03f)
            .Cubo("Telaio", -0.18f, 0.22f, -0.18f, 0.035f, 0.44f, 0.035f)
            .Cubo("Telaio", 0.18f, 0.22f, -0.18f, 0.035f, 0.44f, 0.035f)
            .Cubo("Telaio", -0.18f, 0.43f, 0.2f, 0.035f, 0.86f, 0.035f)
            .Cubo("Telaio", 0.18f, 0.43f, 0.2f, 0.035f, 0.86f, 0.035f));

        s.Add(new Scheda { codice = "lampada_terra", nome = "Lampada da terra", prezzo = 3000, luce = 1.5f, colori = new[] { new Color(0.95f, 0.88f, 0.72f), new Color(0.80f, 0.35f, 0.25f), new Color(0.35f, 0.50f, 0.60f) } }
            .Cilindro("Telaio", 0f, 0.015f, 0f, 0.3f, 0.03f, 0.3f)
            .Cilindro("Telaio", 0f, 0.75f, 0f, 0.03f, 1.45f, 0.03f)
            .Cilindro("tinta", 0f, 1.55f, 0f, 0.36f, 0.28f, 0.36f));

        s.Add(new Scheda { codice = "lampada_soffitto", nome = "Lampada a soffitto", prezzo = 3500, superficie = SuperficieArredo.Soffitto, luce = -0.95f, colori = vivaci }
            .Cilindro("Telaio", 0f, -0.01f, 0f, 0.12f, 0.02f, 0.12f)
            .Cilindro("Telaio", 0f, -0.36f, 0f, 0.015f, 0.7f, 0.015f, false)
            .Cilindro("tinta", 0f, -0.75f, 0f, 0.14f, 0.1f, 0.14f, false)
            .Cilindro("tinta", 0f, -0.83f, 0f, 0.36f, 0.08f, 0.36f)
            .Sfera("Lampadina", 0f, -0.87f, 0f, 0.12f, 0.12f, 0.12f, false));

        s.Add(new Scheda { codice = "quadro", nome = "Quadro", prezzo = 2000, superficie = SuperficieArredo.Parete, colori = new[] { new Color(0.86f, 0.55f, 0.25f), new Color(0.25f, 0.45f, 0.60f), new Color(0.55f, 0.25f, 0.35f), new Color(0.35f, 0.50f, 0.30f) } }
            .Cubo("Legno", 0f, 0f, 0f, 0.8f, 0.6f, 0.04f)
            .Cubo("tinta", 0f, 0f, -0.019f, 0.72f, 0.52f, 0.01f, false)
            .Cilindro("Carta", 0.17f, 0.1f, -0.025f, 0.16f, 0.005f, 0.16f, false, 90f)
            .Cubo("Legno", 0f, -0.19f, -0.025f, 0.72f, 0.14f, 0.004f, false)
            .Cubo("Carta", -0.14f, -0.06f, -0.027f, 0.18f, 0.18f, 0.004f, false, 0f, 45f));

        s.Add(new Scheda { codice = "pianta", nome = "Pianta", prezzo = 1500, colori = new[] { new Color(0.70f, 0.38f, 0.25f), new Color(0.90f, 0.88f, 0.84f), new Color(0.20f, 0.21f, 0.23f) } }
            .Cilindro("tinta", 0f, 0.16f, 0f, 0.34f, 0.32f, 0.34f)
            .Cilindro("tinta", 0f, 0.31f, 0f, 0.39f, 0.05f, 0.39f, false)
            .Cilindro("Legno", 0f, 0.5f, 0f, 0.05f, 0.4f, 0.05f, false)
            .Sfera("Foglie", 0f, 0.85f, 0f, 0.5f, 0.55f, 0.5f)
            .Sfera("Foglie", 0.14f, 1.08f, 0.05f, 0.34f, 0.38f, 0.34f, false)
            .Sfera("Foglie", -0.13f, 1.02f, -0.06f, 0.32f, 0.34f, 0.32f, false));

        s.Add(new Scheda { codice = "panchina", nome = "Panchina da giardino", prezzo = 6000, colori = legni }
            .Cubo("tinta", 0f, 0.45f, -0.14f, 1.4f, 0.04f, 0.12f)
            .Cubo("tinta", 0f, 0.45f, 0f, 1.4f, 0.04f, 0.12f)
            .Cubo("tinta", 0f, 0.45f, 0.14f, 1.4f, 0.04f, 0.12f)
            .Cubo("tinta", 0f, 0.66f, 0.23f, 1.4f, 0.12f, 0.04f)
            .Cubo("tinta", 0f, 0.82f, 0.25f, 1.4f, 0.12f, 0.04f)
            .Cubo("Telaio", -0.6f, 0.215f, 0f, 0.06f, 0.43f, 0.4f)
            .Cubo("Telaio", 0.6f, 0.215f, 0f, 0.06f, 0.43f, 0.4f)
            .Cubo("Telaio", -0.6f, 0.65f, 0.265f, 0.05f, 0.46f, 0.03f)
            .Cubo("Telaio", 0.6f, 0.65f, 0.265f, 0.05f, 0.46f, 0.03f));

        s.Add(new Scheda { codice = "tavolo_ombrellone", nome = "Tavolo con ombrellone", prezzo = 11000, piano = true, colori = vivaci }
            .Cilindro("Metallo", 0f, 0.03f, 0f, 0.5f, 0.06f, 0.5f)
            .Cilindro("Legno", 0f, 0.72f, 0f, 1f, 0.04f, 1f)
            .Cilindro("Metallo", 0f, 1.2f, 0f, 0.05f, 2.3f, 0.05f)
            .Cilindro("tinta", 0f, 2.12f, 0f, 2.1f, 0.05f, 2.1f, false)
            .Cilindro("tinta", 0f, 2.19f, 0f, 1.6f, 0.1f, 1.6f, false)
            .Cilindro("tinta", 0f, 2.28f, 0f, 1f, 0.1f, 1f, false)
            .Cilindro("tinta", 0f, 2.36f, 0f, 0.4f, 0.08f, 0.4f, false));

        s.Add(new Scheda { codice = "siepe", nome = "Fioriera con siepe", prezzo = 4000, colori = legni }
            .Cubo("tinta", 0f, 0.18f, 0f, 1.2f, 0.36f, 0.36f)
            .Cubo("Foglie", 0f, 0.62f, 0f, 1.12f, 0.56f, 0.3f)
            .Sfera("Foglie", -0.35f, 0.88f, 0f, 0.4f, 0.24f, 0.32f, false)
            .Sfera("Foglie", 0.02f, 0.9f, 0f, 0.42f, 0.24f, 0.32f, false)
            .Sfera("Foglie", 0.37f, 0.87f, 0f, 0.38f, 0.24f, 0.32f, false));
        return s;
    }

    // Centro e larghezza delle vaschette nel banco frigo, da sinistra a destra (vista dal lato clienti)
    public static readonly string[] OrdineVaschette = { "insalata", "pomodoro", "cipolla", "salsa_bianca", "salsa_piccante" };
    public static readonly float[] CentroVaschette = { -0.82f, -0.36f, 0.1f, 0.52f, 0.9f };
    public static readonly float[] LarghezzaVaschette = { 0.44f, 0.44f, 0.44f, 0.36f, 0.36f };
    public const float ProfonditaVaschette = 0.3f;
    public const float ZVaschette = -0.325f;
    public const float FondoVaschette = 0.15f;

    /// <summary>Banco refrigerato da 3 metri con il vano per le vaschette. Clienti verso -Z, cucina verso +Z.</summary>
    public static Scheda BancoFrigo()
    {
        Scheda s = new Scheda { codice = "banco_frigo", nome = "Banco frigo" };
        s.Cubo("Telaio", 0f, 0.05f, 0f, 2.9f, 0.1f, 0.9f)
            .Cubo("Metallo", 0f, 0.47f, 0f, 3f, 0.74f, 0.98f)
            // Piano: lavoro dietro, bordo davanti, due fianchi. In mezzo resta il vano freddo.
            .Cubo("Acciaio", 0f, 0.92f, 0.165f, 3f, 0.16f, 0.67f)
            .Cubo("Acciaio", 0f, 0.92f, -0.49f, 3f, 0.16f, 0.02f)
            .Cubo("Acciaio", -1.28f, 0.92f, -0.325f, 0.44f, 0.16f, 0.31f)
            .Cubo("Acciaio", 1.3f, 0.92f, -0.325f, 0.4f, 0.16f, 0.31f)
            .Cubo("Telaio", 0.02f, 0.843f, -0.325f, 2.16f, 0.006f, 0.31f)
            // Lato clienti
            .Cubo("Rosso", 0f, 0.47f, -0.495f, 2.9f, 0.62f, 0.02f)
            .Cubo("Acciaio", 0f, 0.80f, -0.495f, 2.9f, 0.03f, 0.024f)
            .Cubo("Acciaio", 0f, 0.14f, -0.495f, 2.9f, 0.03f, 0.024f);

        // Parafiato in vetro con montanti
        s.Cubo("Vetro", 0f, 1.15f, -0.49f, 2.9f, 0.3f, 0.01f)
            .Cubo("Vetro", 0f, 1.305f, -0.37f, 2.9f, 0.01f, 0.25f);
        foreach (float x in new[] { -1.46f, 1.46f })
        {
            s.Cubo("Acciaio", x, 1.155f, -0.49f, 0.02f, 0.31f, 0.02f).Cubo("Acciaio", x, 1.305f, -0.37f, 0.02f, 0.02f, 0.25f);
        }

        // Lato cucina: tre sportelli con maniglia e guarnizione, termostato, griglia del motore
        foreach (float x in new[] { -0.99f, -0.05f, 0.89f })
        {
            s.Cubo("Telaio", x, 0.45f, 0.488f, 0.91f, 0.6f, 0.012f)
                .Cubo("Acciaio", x, 0.45f, 0.5f, 0.89f, 0.58f, 0.03f)
                .Cubo("Telaio", x, 0.69f, 0.525f, 0.4f, 0.025f, 0.03f);
        }
        s.Cubo("Telaio", 1.42f, 0.45f, 0.49f, 0.1f, 0.58f, 0.012f);
        for (int i = 0; i < 6; i++) s.Cubo("Metallo", 1.42f, 0.24f + i * 0.08f, 0.498f, 0.09f, 0.02f, 0.012f);
        s.Cubo("Telaio", 1.3f, 0.79f, 0.495f, 0.16f, 0.05f, 0.016f).Cubo("Schermo", 1.3f, 0.79f, 0.504f, 0.11f, 0.03f, 0.004f);
        return s;
    }

    /// <summary>Vaschetta in acciaio con il bordo a filo del piano: origine al centro, all'altezza del bordo.</summary>
    public static Scheda Vaschetta(float largo)
    {
        const float t = 0.005f;
        float mx = largo / 2f - 0.008f, mz = ProfonditaVaschette / 2f - 0.004f, h = FondoVaschette;
        return new Scheda { codice = "vaschetta", nome = "Vaschetta" }
            .Cubo("Acciaio", 0f, -h, 0f, mx * 2f, t, mz * 2f)
            .Cubo("Acciaio", -mx, -h / 2f, 0f, t, h, mz * 2f)
            .Cubo("Acciaio", mx, -h / 2f, 0f, t, h, mz * 2f)
            .Cubo("Acciaio", 0f, -h / 2f, -mz, mx * 2f, h, t)
            .Cubo("Acciaio", 0f, -h / 2f, mz, mx * 2f, h, t)
            .Cubo("Acciaio", -mx, 0.003f, 0f, 0.018f, 0.006f, mz * 2f + 0.018f)
            .Cubo("Acciaio", mx, 0.003f, 0f, 0.018f, 0.006f, mz * 2f + 0.018f)
            .Cubo("Acciaio", 0f, 0.003f, -mz, mx * 2f, 0.006f, 0.018f)
            .Cubo("Acciaio", 0f, 0.003f, mz, mx * 2f, 0.006f, 0.018f);
    }

    /// <summary>Pannello con le resistenze dietro la carne: origine a terra, al centro del girarrosto.</summary>
    public static Scheda Riscaldatore()
    {
        Scheda s = new Scheda { codice = "riscaldatore", nome = "Riscaldatore" }
            .Cubo("Acciaio", 0f, 1.56f, 0.37f, 0.74f, 1.12f, 0.03f)
            .Cubo("Acciaio", -0.36f, 1.56f, 0.31f, 0.02f, 1.12f, 0.12f)
            .Cubo("Acciaio", 0.36f, 1.56f, 0.31f, 0.02f, 1.12f, 0.12f);
        for (int i = 0; i < 5; i++) s.Cubo("tinta", 0f, 1.16f + i * 0.2f, 0.34f, 0.62f, 0.07f, 0.03f);
        return s;
    }

    /// <summary>Interruttore: origine al centro del pannellino. La "tinta" è la spia.</summary>
    public static Scheda Interruttore()
    {
        return new Scheda { codice = "interruttore", nome = "Interruttore" }
            .Cubo("Telaio", 0f, 0f, 0f, 0.3f, 0.15f, 0.03f)
            .Cilindro("Acciaio", -0.06f, 0f, -0.025f, 0.08f, 0.03f, 0.08f, false, 90f)
            .Cubo("Telaio", -0.06f, 0.015f, -0.042f, 0.012f, 0.05f, 0.006f, false)
            .Sfera("tinta", 0.08f, 0f, -0.018f, 0.045f, 0.045f, 0.03f, false);
    }

    public static Color ColoreMateriale(string nome)
    {
        switch (nome)
        {
            case "Telaio": return new Color(0.13f, 0.14f, 0.15f);
            case "Metallo": return new Color(0.62f, 0.64f, 0.66f);
            case "Schermo": return new Color(0.25f, 0.55f, 0.8f);
            case "Legno": return new Color(0.5f, 0.34f, 0.2f);
            case "Carta": return new Color(0.93f, 0.92f, 0.88f);
            case "Acciaio": return new Color(0.78f, 0.8f, 0.82f);
            case "Vetri auto": return new Color(0.12f, 0.16f, 0.2f);
            case "Fari": return new Color(1f, 0.97f, 0.85f);
            case "Gomma": return new Color(0.06f, 0.06f, 0.065f);
            case "Terra": return new Color(0.27f, 0.2f, 0.14f);
            case "Cordolo": return new Color(0.7f, 0.69f, 0.66f);
            case "Cornice": return new Color(0.82f, 0.79f, 0.72f);
            case "Segnaletica": return new Color(0.92f, 0.92f, 0.9f);
            case "Insegna": return new Color(0.5f, 0.09f, 0.07f);
            case "Intonaco ocra": return new Color(0.86f, 0.7f, 0.48f);
            case "Buio": return new Color(0.02f, 0.02f, 0.025f);
            case "Blu": return new Color(0.15f, 0.35f, 0.7f);
            case "Sacco": return new Color(0.07f, 0.07f, 0.08f);
            case "Frange": return new Color(0.88f, 0.87f, 0.82f);
            case "Spugna": return new Color(0.96f, 0.82f, 0.25f);
            case "Abrasivo": return new Color(0.15f, 0.45f, 0.25f);
            case "Cassonetto": return new Color(0.16f, 0.36f, 0.24f);
            case "Rosso": return new Color(0.72f, 0.14f, 0.12f);
            case "Foglie": return new Color(0.22f, 0.45f, 0.18f);
            case "Lampadina": return new Color(1f, 0.93f, 0.7f);
            case "Mattone": return new Color(0.62f, 0.3f, 0.2f);
            case "Argilla": return new Color(0.84f, 0.72f, 0.58f);
            case "Fuliggine": return new Color(0.09f, 0.075f, 0.065f);
            case "Fuoco": return new Color(1f, 0.52f, 0.08f);
            case "Fiamma": return new Color(1f, 0.84f, 0.3f);
            case "Brace": return new Color(0.95f, 0.3f, 0.08f);
            case "Lattina": return new Color(0.78f, 0.12f, 0.12f);
            case "Lattina blu": return new Color(0.13f, 0.32f, 0.68f);
            case "Sugo": return new Color(0.75f, 0.18f, 0.08f);
            case "Carne pizza": return new Color(0.42f, 0.21f, 0.11f);
            case "Interno frigo": return new Color(0.9f, 0.94f, 0.96f);
            default: return Color.white;
        }
    }
}
