using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tutto ciò che finisce nel file di salvataggio.</summary>
[Serializable]
public class DatiSalvataggio
{
    /// <summary>Da aumentare quando il formato cambia in modo incompatibile.</summary>
    public const int VersioneCorrente = 2;

    // Resta 0 se il file non la contiene: così un file estraneo viene riconosciuto
    public int versione;

    // I salvataggi più vecchi non hanno questi campi: restano i valori iniziali
    public int giorno = 1;
    public int centesimi;
    public int speseDaRiepilogare;
    public bool giardino;
    public bool salaRetro;
    public float reputazione = Reputazione.ValoreIniziale;
    public int clientiServiti;
    public List<string> assunti = new List<string>();
    public List<int> volti = new List<int>(); // Uno per assunto, nello stesso ordine
    public List<string> traguardi = new List<string>();
    public List<DatiRecensione> recensioni = new List<DatiRecensione>();

    public List<DatiPrezzo> listino = new List<DatiPrezzo>();
    public List<DatiForno> forni = new List<DatiForno>();

    public Vector3 posizioneGiocatore;
    public float rotazioneCorpo;
    public float rotazioneTesta;

    public List<DatiOggetto> oggetti = new List<DatiOggetto>();
    public List<DatiGirarrosto> girarrosti = new List<DatiGirarrosto>();
    public List<DatiPostazione> postazioni = new List<DatiPostazione>();
    public List<DatiConsegna> consegne = new List<DatiConsegna>();

    public List<DatiArredo> arredi = new List<DatiArredo>();

    public List<DatiSuperficie> superfici = new List<DatiSuperficie>();
    public List<DatiMacchia> macchie = new List<DatiMacchia>();

    /// <summary>Oggetti presenti nella scena di partenza che il giocatore ha eliminato.</summary>
    public List<string> idEliminati = new List<string>();
}

/// <summary>Stato salvato di un singolo oggetto raccoglibile.</summary>
[Serializable]
public class DatiOggetto
{
    public string id;
    public Vector3 posizione;
    public Quaternion rotazione;

    // Servono a ricreare l'oggetto se non è già nella scena
    public string tipo;
    public bool creatoInGioco;

    // Usati solo dai kebab
    public List<string> ingredienti = new List<string>();
    public float cotturaCarne;
    public bool incartato;

    // Usato solo da pizze e patatine, che per la cottura usano cotturaCarne
    public bool aLegna;

    // Usati solo dalle scatole
    public string prodotto;
    public int quantita;
}

/// <summary>Posizione e colore di un mobile.</summary>
[Serializable]
public class DatiArredo
{
    public string id;
    public string codice; // Vuoto per i mobili che fanno parte del locale
    public bool creatoInGioco;
    public Vector3 posizione;
    public Quaternion rotazione;
    public int colore;
}

/// <summary>Finitura scelta per un muro o un pavimento.</summary>
[Serializable]
public class DatiSuperficie
{
    public string id;
    public string finitura;
}

[Serializable]
public class DatiMacchia
{
    public bool sulMuro;
    public int variante;
    public Vector3 posizione;
    public Quaternion rotazione;
    public float misura;
    public float quantita;
}

/// <summary>Prezzo scelto per un piatto.</summary>
[Serializable]
public class DatiPrezzo
{
    public string piatto;
    public int prezzo;
    public bool spento;
}

/// <summary>Legna e pietanze rimaste in un forno.</summary>
[Serializable]
public class DatiForno
{
    public string id;
    public int legna;
    public List<DatiInForno> dentro = new List<DatiInForno>();
}

[Serializable]
public class DatiInForno
{
    public string piatto;
    public float cottura;
}

[Serializable]
public class DatiRecensione
{
    public int stelle;
    public string testo;
}

/// <summary>Scorta rimasta in una postazione.</summary>
[Serializable]
public class DatiPostazione
{
    public string id;
    public int quantita;
}

/// <summary>Merce pagata ma non ancora arrivata.</summary>
[Serializable]
public class DatiConsegna
{
    public string prodotto;
    public int scatole;
    public float secondi;
}

/// <summary>Stato salvato di un girarrosto.</summary>
[Serializable]
public class DatiGirarrosto
{
    public string id;
    public float cottura;
    public bool acceso;
    public int porzioniRimaste;
    public int porzioniNelloStrato;
}
