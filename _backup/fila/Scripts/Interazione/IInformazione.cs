/// <summary>
/// Per gli oggetti che mostrano un'informazione quando vengono guardati,
/// anche se in quel momento non si possono usare (per esempio la scorta rimasta).
/// </summary>
public interface IInformazione
{
    /// <summary>Testo da mostrare, oppure null.</summary>
    string Informazione { get; }
}
