using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Collega ogni suono ai suoi file. Volume e varianti si cambiano dall'Inspector, senza codice.</summary>
[CreateAssetMenu(menuName = "Kebab Simulator/Libreria suoni", fileName = "Suoni")]
public class LibreriaSuoni : ScriptableObject
{
    [Serializable]
    public class Voce
    {
        public Suono suono;

        [Tooltip("Se ce n'è più di uno, ne viene scelto uno a caso.")]
        public AudioClip[] clip;

        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("Variazione casuale dell'altezza: evita che lo stesso suono stanchi.")]
        [Range(0f, 0.5f)] public float variazione = 0.05f;
    }

    public List<Voce> voci = new List<Voce>();

    public Voce Trova(Suono suono) => voci.Find(v => v.suono == suono);
}
