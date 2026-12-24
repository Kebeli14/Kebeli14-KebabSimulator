/// <summary>
/// Tutto ciò con cui il giocatore può interagire premendo E
/// (oggetti da raccogliere, spiedo, vaschette, e in futuro cassa e porte).
/// L'oggetto deve avere un Collider su di sé o su un figlio.
/// </summary>
public interface IInteragibile
{
    /// <summary>
    /// Testo dell'azione possibile adesso, per esempio "Raccogli Piadina".
    /// Restituisce null se in questo momento non si può fare nulla.
    /// </summary>
    string Suggerimento(Interazione giocatore);

    /// <summary>Esegue l'azione. Viene chiamato solo se Suggerimento non è null.</summary>
    void Interagisci(Interazione giocatore);
}
