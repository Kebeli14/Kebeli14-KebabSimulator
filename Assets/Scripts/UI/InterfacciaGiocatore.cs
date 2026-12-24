using UnityEngine;
using UnityEngine.UI;

/// <summary>Mostra il suggerimento in alto a destra e i messaggi temporanei.</summary>
public class InterfacciaGiocatore : MonoBehaviour
{
    [SerializeField] private Interazione interazione;
    [SerializeField] private Text testoSuggerimento;
    [SerializeField] private Text testoNotifica;
    [SerializeField] private Image mirino;

    [Header("Aspetto")]
    [SerializeField] private Color mirinoNormale = Color.white;
    [SerializeField] private Color mirinoAttivo = new Color(1f, 0.75f, 0.2f);
    [SerializeField] private float durataNotifica = 2f;

    private float fineNotifica;

    private void OnEnable()
    {
        Notifiche.NuovoMessaggio += MostraNotifica;
        testoNotifica.text = "";

        interazione.SuggerimentoCambiato += MostraSuggerimento;
        MostraSuggerimento(interazione.SuggerimentoAttuale);
    }

    private void OnDisable()
    {
        Notifiche.NuovoMessaggio -= MostraNotifica;
        if (interazione != null) interazione.SuggerimentoCambiato -= MostraSuggerimento;
    }

    private void Update()
    {
        if (testoNotifica.text.Length > 0 && Time.unscaledTime >= fineNotifica) testoNotifica.text = "";
    }

    private void MostraSuggerimento(string testo)
    {
        testoSuggerimento.text = testo;
        if (mirino != null) mirino.color = interazione.HaBersaglio ? mirinoAttivo : mirinoNormale;
    }

    private void MostraNotifica(string testo)
    {
        testoNotifica.text = testo;
        fineNotifica = Time.unscaledTime + durataNotifica;
    }
}
