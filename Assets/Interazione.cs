using UnityEngine;

public class Interazione : MonoBehaviour
{
    [Header("Impostazioni")]
    public float distanzaMassima = 3f;
    public Transform puntoMano;

    private GameObject oggettoInMano;
    private Rigidbody rbInMano;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (oggettoInMano == null)
            {
                ProvaARaccogliere();
            }
            else
            {
                PosaOggetto();
            }
        }
    }

    void ProvaARaccogliere()
    {
        // Spara un raggio invisibile dal centro della telecamera
        Ray raggio = new Ray(transform.position, transform.forward);
        if (Physics.Raycast(raggio, out RaycastHit colpito, distanzaMassima))
        {
            if (colpito.collider.CompareTag("Raccoglibile"))
            {
                oggettoInMano = colpito.collider.gameObject;
                rbInMano = oggettoInMano.GetComponent<Rigidbody>();

                if (rbInMano != null)
                {
                    rbInMano.isKinematic = true; // Disattiva la gravità mentre è in mano
                }

                // Attacca l'oggetto alla mano
                oggettoInMano.transform.SetParent(puntoMano);
                oggettoInMano.transform.localPosition = Vector3.zero;
                oggettoInMano.transform.localRotation = Quaternion.identity;
            }
        }
    }

    void PosaOggetto()
    {
        // Sgancia l'oggetto dalla mano
        oggettoInMano.transform.SetParent(null);

        if (rbInMano != null)
        {
            rbInMano.isKinematic = false; // Riattiva la gravità
            // Lo lascia cadere dolcemente davanti a sé
            rbInMano.linearVelocity = Vector3.zero;
        }

        oggettoInMano = null;
        rbInMano = null;
    }
}
