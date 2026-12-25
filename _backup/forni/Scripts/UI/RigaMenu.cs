using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Un piatto nella scheda Menu del computer: prezzo, giudizio dei clienti e interruttore.</summary>
public class RigaMenu : MonoBehaviour
{
    [SerializeField] private Text testoNome;
    [SerializeField] private Text testoDettagli;
    [SerializeField] private Text testoPrezzo;
    [SerializeField] private Text testoGiudizio;
    [SerializeField] private Button meno;
    [SerializeField] private Button piu;
    [SerializeField] private Button interruttore;
    [SerializeField] private Text testoInterruttore;

    private static readonly Color buono = new Color(0.5f, 0.9f, 0.5f);
    private static readonly Color normale = new Color(0.85f, 0.88f, 0.9f);
    private static readonly Color alto = new Color(1f, 0.75f, 0.3f);
    private static readonly Color esagerato = new Color(1f, 0.42f, 0.35f);

    private Piatto piatto;
    private Listino listino;

    public void Prepara(Piatto p, Listino l, Action cambiato)
    {
        piatto = p;
        listino = l;
        meno.onClick.AddListener(() => { listino.Cambia(piatto, -Listino.Passo); cambiato(); });
        piu.onClick.AddListener(() => { listino.Cambia(piatto, Listino.Passo); cambiato(); });
        interruttore.onClick.AddListener(() => { listino.Attiva(piatto, !listino.Attivo(piatto)); cambiato(); });
    }

    public void Aggiorna()
    {
        bool attivo = listino.Attivo(piatto);
        string manca = listino.Mancanza(piatto);
        testoNome.text = piatto.nome;
        testoDettagli.text = (manca ?? (piatto.EKebab ? "Più € 0,50 per ogni ingrediente" : "Scorte: " + Magazzino.QuantitaDi(piatto.prodotto)))
            + "\nPrezzo giusto: " + Euro.Formatta(piatto.prezzoConsigliato);
        testoDettagli.color = manca != null ? alto : new Color(0.75f, 0.78f, 0.8f);
        testoPrezzo.text = Euro.Formatta(listino.Prezzo(piatto));

        string giudizio = listino.Giudizio(piatto);
        testoGiudizio.text = giudizio;
        testoGiudizio.color = giudizio == "conveniente" ? buono : giudizio == "giusto" ? normale : giudizio == "caro" ? alto : esagerato;
        testoInterruttore.text = attivo ? "In vendita" : "Tolto";
        interruttore.image.color = attivo ? new Color(0.16f, 0.55f, 0.25f) : new Color(0.35f, 0.38f, 0.42f);
    }
}
