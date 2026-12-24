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

    public static Color ColoreMateriale(string nome)
    {
        switch (nome)
        {
            case "Telaio": return new Color(0.13f, 0.14f, 0.15f);
            case "Metallo": return new Color(0.62f, 0.64f, 0.66f);
            case "Schermo": return new Color(0.25f, 0.55f, 0.8f);
            case "Legno": return new Color(0.5f, 0.34f, 0.2f);
            case "Carta": return new Color(0.93f, 0.92f, 0.88f);
            case "Foglie": return new Color(0.22f, 0.45f, 0.18f);
            case "Lampadina": return new Color(1f, 0.93f, 0.7f);
            default: return Color.white;
        }
    }
}
