using UnityEngine;

public enum SurfaceKind
{   Stone,
    Sand,
    Wood,
    Water,
    Dirt,
    Grass,
    Gravel 
}

public class FootstepSurface : MonoBehaviour
{
    [Tooltip("Valmis alusta listasta. Käytetään, jos Custom Name on tyhjä.")]
    public SurfaceKind kind = SurfaceKind.Stone;

    [Tooltip("Valinnainen oma alustan nimi, esim. Forest. Jos kenttä on täytetty, se ohittaa Kind-valinnan. " +
             "Äänen nimeksi tulee Sound Prefix + tämä nimi, esim. Footstep_Forest. " +
             "Nimen pitää olla täsmälleen sama kuin AudioManagerin Sound Effects -listassa (isot ja pienet kirjaimet merkitsevät).")]
    public string customName = "";

    // Alustan nimi, jonka perusteella ääni haetaan
    public string SurfaceName =>
        string.IsNullOrWhiteSpace(customName) ? kind.ToString() : customName.Trim();
}