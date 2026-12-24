/// <summary>
/// Tutto ciò con cui il giocatore può interagire premendo E
/// (oggetti da raccogliere, e in futuro spiedo, cassa, porte...).
/// L'oggetto deve avere un Collider su di sé o su un figlio.
/// </summary>
public interface IInteragibile
{
    /// <summary>Testo mostrato sotto il mirino, per esempio "Raccogli Piadina".</summary>
    string Suggerimento { get; }

    /// <summary>Dice se l'azione è possibile adesso (per esempio se la mano è libera).</summary>
    bool PuoInteragire(Interazione giocatore);

    /// <summary>Esegue l'azione.</summary>
    void Interagisci(Interazione giocatore);
}
