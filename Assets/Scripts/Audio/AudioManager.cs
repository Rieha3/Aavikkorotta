using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pelin keskitetty audiojärjestelmä.
///
/// AudioManager vastaa myöhemmin musiikin, ääniefektien ja
/// ympäristöäänien hallinnasta sekä niiden käynnistämisestä.
///
/// Varsinaiset yksittäisten äänien asetukset tallennetaan
/// AudioEntry-olioihin.
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ---------------------------------------------------------
    // AUDIO SOURCES
    // ---------------------------------------------------------

    /// <summary>
    /// AudioSource, jota käytetään musiikin toistamiseen.
    /// </summary>
    [Header("AUDIO SOURCES")]
    [Tooltip("AudioSource, jota käytetään musiikin toistamiseen.")]
    public AudioSource musicSource;

    /// <summary>
    /// AudioSource, jota käytetään tavallisten ääniefektien toistamiseen.
    /// </summary>
    [Tooltip("AudioSource, jota käytetään ääniefektien toistamiseen.")]
    public AudioSource sfxSource;

    /// <summary>
    /// AudioSource, jota käytetään jatkuvien ympäristöäänien toistamiseen.
    /// </summary>
    [Tooltip("AudioSource, jota käytetään ympäristöäänien toistamiseen.")]
    public AudioSource ambientSource;

    // ---------------------------------------------------------
    // MUSIC
    // ---------------------------------------------------------

    /// <summary>
    /// Pelissä käytettävät musiikit.
    ///
    /// Jokaisella listan AudioEntryllä voi olla oma nimi,
    /// äänenvoimakkuus, pitch, delay, loop-asetus jne.
    /// </summary>
    [Header("MUSIC")]
    [Tooltip("Kaikki AudioManagerin hallitsemat musiikit.")]
    public AudioEntry[] music;


    // ---------------------------------------------------------
    // SOUND EFFECTS
    // ---------------------------------------------------------

    /// <summary>
    /// Pelissä käytettävät tavalliset ääniefektit.
    ///
    /// Esimerkiksi:
    /// - BirdFlock
    /// - Footstep
    /// - Explosion
    /// - Door
    ///
    /// Yksi AudioEntry voi sisältää useita vaihtoehtoisia clippejä.
    /// </summary>
    [Header("SOUND EFFECTS")]
    [Tooltip("Kaikki AudioManagerin hallitsemat ääniefektit.")]
    public AudioEntry[] soundEffects;


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    /// <summary>
    /// Pelin ympäristöäänet.
    ///
    /// Näitä voivat olla esimerkiksi tuuli, metsä, sade,
    /// kaupungin taustahäly tai jatkuva lintujen ääntely.
    /// </summary>
    [Header("AMBIENT")]
    [Tooltip("Kaikki AudioManagerin hallitsemat ympäristöäänet.")]
    public AudioEntry[] ambient;

    /// <summary>
    /// Soittaa ääniefektin sen AudioEntry-nimen perusteella.
    ///
    /// Jos AudioEntry sisältää useita AudioClippejä,
    /// niistä valitaan satunnaisesti yksi.
    ///
    /// Tämä mahdollistaa esimerkiksi BirdFlock-efektin,
    /// jossa sama tapahtuma voi käyttää useita erilaisia
    /// lintuparven pyrähdysääniä.
    /// </summary>
    /// <param name="audioName">
    /// Soitettavan ääniefektin nimi/ID.
    /// </param>
    public void PlaySFX(string audioName)
    {
        // Etsitään soundEffects-listasta oikealla nimellä oleva ääni.
        AudioEntry entry = System.Array.Find(
            soundEffects,
            sound => sound.audioName == audioName
        );

        // Jos nimeä ei löydy, ilmoitetaan asiasta Consolessa
        // eikä yritetä jatkaa äänen soittamista.
        if (entry == null)
        {
            Debug.LogWarning(
                $"AudioManager: SFX-ääntä '{audioName}' ei löytynyt."
            );

            return;
        }

        // Tarkistetaan, että AudioEntryssä on vähintään yksi AudioClip.
        if (entry.clips == null || entry.clips.Length == 0)
        {
            Debug.LogWarning(
                $"AudioManager: Äänellä '{audioName}' ei ole AudioClippejä."
            );

            return;
        }

        // Valitaan yksi AudioClip satunnaisesti.
        AudioClip selectedClip =
            entry.clips[Random.Range(0, entry.clips.Length)];

        // Aloitetaan normaalista pitch-arvosta.
        float selectedPitch = entry.pitch;

        // Jos Random Pitch on käytössä, arvotaan pitch
        // määritellyltä minPitch-maxPitch-väliltä.
        if (entry.useRandomPitch)
        {
            selectedPitch = Random.Range(entry.minPitch, entry.maxPitch);
        }

        // Asetetaan AudioSourcen ominaisuudet tämän äänen
        // AudioEntry-asetusten perusteella.
        sfxSource.pitch = selectedPitch;
        sfxSource.spatialBlend = entry.spatialBlend;
        sfxSource.minDistance = entry.minDistance;
        sfxSource.maxDistance = entry.maxDistance;

        // PlayOneShot mahdollistaa useiden efektien soimisen
        // samanaikaisesti saman AudioSourcen kautta.
        //
        // Volume annetaan PlayOneShotille erikseen, jolloin
        // AudioEntryn suhteellinen voimakkuus huomioidaan.
        sfxSource.PlayOneShot(selectedClip, entry.volume);
    }

    /// <summary>
    /// Väliaikainen kehitystesti AudioManagerille.
    ///
    /// B-näppäimen painaminen yrittää soittaa BirdFlock-efektin.
    /// Tämä poistetaan myöhemmin, kun varsinainen event-järjestelmä
    /// alkaa käynnistää ääniä.
    /// </summary>
    /// <summary>
    /// Väliaikainen kehitystesti AudioManagerille.
    ///
    /// B-näppäimen painaminen yrittää soittaa BirdFlock-efektin.
    /// Käyttää projektin New Input System -järjestelmää.
    /// Tämä testikoodi poistetaan myöhemmin, kun varsinaiset
    /// pelin eventit käynnistävät äänet.
    /// </summary>
    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.bKey.wasPressedThisFrame)
        {
            

            PlaySFX("BirdFlock");
        }
    }
}
