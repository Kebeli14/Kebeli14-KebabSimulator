using UnityEngine;

/// <summary>Inquadratura della strada dietro al menu iniziale: oscilla appena, come tenuta a mano.</summary>
public class CameraMenu : MonoBehaviour
{
    [SerializeField] private float gradi = 1.2f;
    [SerializeField] private float velocita = 0.12f;

    private Quaternion partenza;

    private void Awake() => partenza = transform.rotation;

    private void Update()
    {
        float t = Time.unscaledTime * velocita * Mathf.PI * 2f;
        transform.rotation = partenza * Quaternion.Euler(Mathf.Sin(t * 0.7f) * gradi * 0.4f, Mathf.Sin(t) * gradi, 0f);
    }
}
