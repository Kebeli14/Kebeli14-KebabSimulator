/// <summary>
/// Per i componenti che aggiungono dati propri a un OggettoRaccoglibile salvato
/// (per esempio gli ingredienti di un kebab).
/// </summary>
public interface IStatoOggetto
{
    void Scrivi(DatiOggetto dati);
    void Leggi(DatiOggetto dati);
}
