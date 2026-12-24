/// <summary>
/// Tutti i suoni del gioco. I numeri finiscono negli asset: aggiungi voci nuove
/// in fondo e non cambiare quelle esistenti.
/// </summary>
public enum Suono
{
    Nessuno = 0,

    // Movimento e porta
    Passo = 1, PassoCliente = 2, Campanello = 3, PortaApri = 4, PortaChiudi = 5,

    // Cucina
    Carne = 10, SalsaBianca = 11, SalsaPiccante = 12, Insalata = 13, Pomodoro = 14, Cipolla = 15,
    Piadina = 16, Carta = 17, Sfrigolio = 18, Riempi = 19,

    // Oggetti
    Raccogli = 20, Posa = 21, Scatola = 22, Cestino = 23, PiazzaMobile = 24, RuotaMobile = 25,

    // Clienti
    VoceOrdina = 30, VoceFelice = 31, VoceArrabbiata = 32,

    // Soldi e avvisi
    Cassa = 40, Monete = 41, OrdineInviato = 42, Consegna = 43, Apertura = 44, FineGiornata = 45, Errore = 46, Click = 47,

    // Ambiente
    Citta = 50, Motore = 51,

    // Ristrutturazione
    Strofina = 60, Pulito = 61, Rullo = 62, Sacco = 63, ObiettivoFatto = 64
}
