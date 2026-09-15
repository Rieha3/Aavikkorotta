using UnityEngine;

/// <summary>
/// Sisältää yhden AudioManageriin lisättävän äänen asetukset.
///
/// AudioEntry ei ole oma GameObject eikä MonoBehaviour.
/// Se on tietopaketti, joka näkyy AudioManagerin Inspectorissa.
///
/// Yksi AudioEntry voi sisältää yhden tai useamman AudioClipin.
/// Jos clippejä on useita, AudioManager voi myöhemmin valita
/// niistä satunnaisesti yhden. Tämä sopii esimerkiksi
/// linnuille, askeläänille ja muille vaihteleville ääniefekteille.
/// </summary>
[System.Serializable]
public class AudioEntry
{
    // ---------------------------------------------------------
    // IDENTIFICATION
    // ---------------------------------------------------------

    /// <summary>
    /// Äänen yksilöllinen nimi/ID.
    ///
    /// Muu pelikoodi voi myöhemmin pyytää AudioManageria
    /// soittamaan äänen tällä nimellä, esimerkiksi:
    ///
    /// PlaySFX("BirdFlock");
    /// </summary>
    [Tooltip("Äänen yksilöllinen nimi/ID, esimerkiksi BirdFlock.")]
    public string audioName;


    // ---------------------------------------------------------
    // AUDIO CLIPS
    // ---------------------------------------------------------

    /// <summary>
    /// Tähän voidaan lisätä yksi tai useampi vaihtoehtoinen AudioClip.
    ///
    /// Esimerkiksi BirdFlock voi sisältää useita erilaisia
    /// lintuparven pyrähdysääniä. AudioManager valitsee myöhemmin
    /// yhden niistä satunnaisesti aina ääntä soitettaessa.
    /// </summary>
    [Tooltip("Yksi tai useampi vaihtoehtoinen AudioClip tälle äänelle.")]
    public AudioClip[] clips;


    // ---------------------------------------------------------
    // VOLUME
    // ---------------------------------------------------------

    /// <summary>
    /// Tämän yksittäisen äänen suhteellinen äänenvoimakkuus.
    ///
    /// 0 = äänetön
    /// 1 = täysi äänenvoimakkuus
    ///
    /// Lopulliseen voimakkuuteen voivat myöhemmin vaikuttaa myös
    /// esimerkiksi SFX-, Music- ja Master-tasot AudioMixerissa.
    /// </summary>
    [Range(0f, 1f)]
    [Tooltip("Tämän äänen suhteellinen äänenvoimakkuus.")]
    public float volume = 1f;


    // ---------------------------------------------------------
    // PITCH / PLAYBACK SPEED
    // ---------------------------------------------------------

    /// <summary>
    /// Äänen normaali pitch eli toistonopeus.
    ///
    /// 1 = alkuperäinen nopeus
    /// alle 1 = hitaampi ja matalampi
    /// yli 1 = nopeampi ja korkeampi
    ///
    /// Unityn pitch muuttaa sekä äänen nopeutta että sävelkorkeutta.
    /// </summary>
    [Range(0.1f, 3f)]
    [Tooltip("Äänen perus-pitch. 1 = alkuperäinen nopeus.")]
    public float pitch = 1f;


    // ---------------------------------------------------------
    // RANDOM PITCH
    // ---------------------------------------------------------

    /// <summary>
    /// Kun tämä on käytössä, pitchiin lisätään myöhemmin
    /// satunnaista vaihtelua.
    ///
    /// Tämä auttaa estämään esimerkiksi lintu- tai askelääniä
    /// kuulostamasta täysin identtisiltä jokaisella toistolla.
    /// </summary>
    [Tooltip("Käytetäänkö satunnaista pitch-vaihtelua?")]
    public bool useRandomPitch = false;

    /// <summary>
    /// Pienin sallittu pitch satunnaisvaihtelua käytettäessä.
    /// </summary>
    [Range(0.1f, 3f)]
    public float minPitch = 0.95f;

    /// <summary>
    /// Suurin sallittu pitch satunnaisvaihtelua käytettäessä.
    /// </summary>
    [Range(0.1f, 3f)]
    public float maxPitch = 1.05f;


    // ---------------------------------------------------------
    // DELAY
    // ---------------------------------------------------------

    /// <summary>
    /// Viive sekunteina ennen äänen käynnistymistä.
    /// </summary>
    [Range(0f, 10f)]
    [Tooltip("Kuinka monta sekuntia odotetaan ennen äänen käynnistämistä.")]
    public float delay = 0f;


    // ---------------------------------------------------------
    // LOOP
    // ---------------------------------------------------------

    /// <summary>
    /// Jos true, ääntä voidaan toistaa jatkuvasti.
    /// Soveltuu esimerkiksi musiikkiin ja ambient-ääniin.
    /// </summary>
    [Tooltip("Toistetaanko ääntä jatkuvasti?")]
    public bool loop = false;


    // ---------------------------------------------------------
    // 2D / 3D AUDIO
    // ---------------------------------------------------------

    /// <summary>
    /// Määrittää kuinka voimakkaasti ääni käyttäytyy 3D-äänenä.
    ///
    /// 0 = täysin 2D
    /// 1 = täysin 3D
    ///
    /// 3D-äänessä AudioListenerin ja äänilähteen sijainnit
    /// vaikuttavat siihen, mistä suunnasta ääni kuuluu.
    /// </summary>
    [Range(0f, 1f)]
    [Tooltip("0 = täysin 2D, 1 = täysin 3D.")]
    public float spatialBlend = 0f;


    /// <summary>
    /// Etäisyys, jonka sisällä 3D-ääni kuuluu täydellä
    /// määritetyllä voimakkuudellaan.
    /// </summary>
    [Min(0f)]
    [Tooltip("3D-äänen minimietäisyys.")]
    public float minDistance = 1f;


    /// <summary>
    /// Etäisyys, jonka jälkeen 3D-ääni on saavuttanut
    /// Unityn vaimennuskäyrän mukaisen minimivoimakkuutensa.
    /// </summary>
    [Min(0.01f)]
    [Tooltip("3D-äänen maksimietäisyys.")]
    public float maxDistance = 50f;
}
