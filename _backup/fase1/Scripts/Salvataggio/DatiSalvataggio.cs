using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tutto ciò che finisce nel file di salvataggio.</summary>
[Serializable]
public class DatiSalvataggio
{
    /// <summary>Da aumentare quando il formato cambia in modo incompatibile.</summary>
    public const int VersioneCorrente = 1;

    // Resta 0 se il file non la contiene: così un file estraneo viene riconosciuto
    public int versione;

    public Vector3 posizioneGiocatore;
    public float rotazioneCorpo;
    public float rotazioneTesta;

    public List<DatiOggetto> oggetti = new List<DatiOggetto>();
}

/// <summary>Posizione salvata di un singolo oggetto.</summary>
[Serializable]
public class DatiOggetto
{
    public string id;
    public Vector3 posizione;
    public Quaternion rotazione;
}
