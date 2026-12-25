using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Obiettivi dopo l'apertura, ognuno con un premio in soldi. Si controllano da soli.</summary>
[RequireComponent(typeof(Reputazione), typeof(Portafoglio))]
public class GestoreTraguardi : MonoBehaviour, ISalvabile
{
    private class Traguardo
    {
        public string codice;
        public string testo;
        public int premio; // centesimi
        public Func<bool> raggiunto;
    }

    [SerializeField] private Espansione giardino;
    [SerializeField] private Espansione sala;

    private const float Intervallo = 1f;

    private GestoreGiornata giornata;
    private GestoreClienti clienti;
    private GestorePersonale personale;
    private Reputazione reputazione;
    private Portafoglio portafoglio;

    private readonly List<Traguardo> traguardi = new List<Traguardo>();
    private readonly HashSet<string> fatti = new HashSet<string>();
    private int clientiServiti;
    private float prossimoControllo;

    public int Fatti => fatti.Count;
    public int Totali => traguardi.Count;

    /// <summary>Il prossimo da raggiungere, oppure null se sono finiti.</summary>
    public string Prossimo
    {
        get
        {
            Traguardo t = traguardi.Find(x => !fatti.Contains(x.codice));
            return t != null ? t.testo + " (premio " + Euro.Formatta(t.premio) + ")" : null;
        }
    }

    private void Awake()
    {
        giornata = GetComponent<GestoreGiornata>();
        clienti = GetComponent<GestoreClienti>();
        personale = GetComponent<GestorePersonale>();
        reputazione = GetComponent<Reputazione>();
        portafoglio = GetComponent<Portafoglio>();

        Aggiungi("dieci_clienti", "Servi 10 clienti", 2000, () => clientiServiti >= 10);
        Aggiungi("due_stelle", "Arriva a 2 stelle", 3000, () => reputazione.Stelle >= 2f);
        Aggiungi("arredamento", "Porta l'arredamento a 40", 4000, () => Arredamento.Punteggio() >= 40);
        Aggiungi("giardino", "Compra il giardino", 5000, () => giardino != null && giardino.Comprata);
        Aggiungi("dipendente", "Assumi un dipendente", 4000, () => personale.QuantiAssunti > 0);
        Aggiungi("tre_stelle", "Arriva a 3,5 stelle", 8000, () => reputazione.Stelle >= 3.5f);
        Aggiungi("sala", "Apri la sala sul retro", 10000, () => sala != null && sala.Comprata);
        Aggiungi("cinque_stelle", "Arriva a 4,5 stelle", 20000, () => reputazione.Stelle >= 4.5f);
    }

    private void Aggiungi(string codice, string testo, int premio, Func<bool> raggiunto)
    {
        traguardi.Add(new Traguardo { codice = codice, testo = testo, premio = premio, raggiunto = raggiunto });
    }

    private void OnEnable()
    {
        GestoreSalvataggio.Registra(this);
        clienti.ClienteServito += Conta;
    }

    private void OnDisable()
    {
        GestoreSalvataggio.Rimuovi(this);
        clienti.ClienteServito -= Conta;
    }

    private void Conta(Valutazione v) => clientiServiti++;

    private void Update()
    {
        if (giornata.Giorno == 0 || Time.time < prossimoControllo) return;
        prossimoControllo = Time.time + Intervallo;

        Traguardo t = traguardi.Find(x => !fatti.Contains(x.codice) && x.raggiunto());
        if (t == null) return;

        fatti.Add(t.codice);
        portafoglio.Incassa(t.premio);
        GestoreSuoni.Riproduci(Suono.ObiettivoFatto);
        Notifiche.Mostra("Traguardo: " + t.testo + "!  +" + Euro.Formatta(t.premio));
    }

    public void Salva(DatiSalvataggio dati)
    {
        dati.traguardi.AddRange(fatti);
        dati.clientiServiti = clientiServiti;
    }

    public void Carica(DatiSalvataggio dati)
    {
        fatti.Clear();
        fatti.UnionWith(dati.traguardi);
        clientiServiti = dati.clientiServiti;
    }
}
