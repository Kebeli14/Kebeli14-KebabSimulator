/// <summary>Scorta che si riempie con una scatola: la usano sia il giocatore sia il cuoco.</summary>
public interface IRifornibile : IScorta
{
    bool PuoRicevere(Scatola scatola);
    void Rifornisci(Scatola scatola);

    /// <summary>Vero quando conviene riempirla prima che finisca.</summary>
    bool ScortaBassa { get; }
}
