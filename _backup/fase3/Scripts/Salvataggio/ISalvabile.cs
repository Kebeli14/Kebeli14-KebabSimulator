/// <summary>
/// Chi ha qualcosa da salvare implementa questa interfaccia e si registra
/// con GestoreSalvataggio.Registra(this) in OnEnable e Rimuovi(this) in OnDisable.
/// </summary>
public interface ISalvabile
{
    /// <summary>Scrive i propri dati nel salvataggio.</summary>
    void Salva(DatiSalvataggio dati);

    /// <summary>Ripristina i propri dati dal salvataggio.</summary>
    void Carica(DatiSalvataggio dati);
}
