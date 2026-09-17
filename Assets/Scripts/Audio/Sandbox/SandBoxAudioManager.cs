using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Pelin keskitetty audiojärjestelmä.
///
/// AudioManager vastaa myöhemmin musiikin, ääniefektien ja
/// ympäristöäänien hallinnasta sekä niiden käynnistämisestä.
///
/// Varsinaiset yksittäisten äänien asetukset tallennetaan
/// AudioEntry-olioihin.
/// </summary>
public class SandBoxAudioManager : MonoBehaviour
{
    // ---------------------------------------------------------
    // SINGLETON
    // ---------------------------------------------------------

    /// <summary>
    /// Viittaus pelin ainoaan aktiiviseen SandboxAudioManageriin.
    ///
    /// Static-ominaisuuden ansiosta sama AudioManager voidaan löytää
    /// mistä tahansa pelikoodista ilman erillistä Inspector-viittausta.
    ///
    /// Esimerkiksi:
    /// SandboxAudioManager.Instance.PlaySFX("BirdFlock");
    /// </summary>
    public static SandBoxAudioManager Instance { get; private set; }

    /// <summary>
    /// Awake suoritetaan, kun AudioManager luodaan.
    ///
    /// Ensimmäisestä SandboxAudioManagerista tehdään singleton-instanssi
    /// ja sen GameObject säilytetään scenevaihtojen yli.
    ///
    /// Jos myöhemmästä scenestä löytyy toinen SandboxAudioManager,
    /// ylimääräinen kopio tuhotaan. Näin pelissä säilyy aina vain
    /// yksi AudioManager.
    /// </summary>
    private void Awake()
    {
        // Jos AudioManageria ei vielä ole, tästä tulee pääinstanssi.
        if (Instance == null)
        {
            Instance = this;

            // Säilyttää koko AudioSystem-GameObjectin ja sen childit
            // (MusicSource, SFXSource ja AmbientSource) scenevaihdossa.
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            // Toinen AudioManager on jo olemassa.
            // Tämä uusi ylimääräinen kopio poistetaan.
            Destroy(gameObject);
        }
    }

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


    // ======== METODIT ======== //
    //
    // 1 PlayMusic(string audioName)
    // 2 StopMusic()
    // 3 PlayAmbient(string audioName)
    // 4 StopAmbient()
    // 5 PlaySFX(string audioName)
    // 6 PlaySFXDelayed(AudioClip clip, float volume, float delay)
    // 7 Update() - TEMPORARY TEST
    // ========================= //



    // 1 //
    /// <summary>
    /// Plays a music entry by its Audio Name.
    ///
    /// The requested music is searched from the Music list.
    /// One of the entry's clips is selected randomly and assigned
    /// directly to MusicSource.
    ///
    /// Unlike short sound effects, music uses AudioSource.Play()
    /// instead of PlayOneShot(), because the MusicSource must keep
    /// ownership of the currently playing track. This also allows
    /// looping and seamless playback across scene changes.
    /// </summary>
    /// <param name="audioName">
    /// The Audio Name of the music entry to play.
    /// </param>
    public void PlayMusic(string audioName)
    {
        AudioEntry entry =
            System.Array.Find(music, sound => sound.audioName == audioName);

        if (entry == null || entry.clips == null || entry.clips.Length == 0)
        {
            Debug.LogWarning($"Music '{audioName}' was not found or has no clips.");
            return;
        }

        // Select one clip from the entry.
        // Intentionally allows a null element if one exists in the array,
        // matching the current AudioEntry behaviour used elsewhere.
        AudioClip selectedClip =
            entry.clips[Random.Range(0, entry.clips.Length)];

        // If this exact music clip is already playing,
        // do not restart it from the beginning.
        if (musicSource.isPlaying && musicSource.clip == selectedClip)
        {
            return;
        }

        musicSource.clip = selectedClip;
        musicSource.volume = entry.volume;
        musicSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        musicSource.loop = entry.loop;

        musicSource.PlayDelayed(entry.delay);
    }

    // 2 //
    /// <summary>
    /// Stops the currently playing music.
    ///
    /// The MusicSource remains available so another music track
    /// can be started later with PlayMusic().
    /// </summary>
    public void StopMusic()
    {
        musicSource.Stop();
    }

    // 3 //
    /// <summary>
    /// Plays an ambient sound by its Audio Name.
    ///
    /// Ambient audio uses its own AudioSource so that environmental
    /// ambience can play continuously at the same time as music
    /// and sound effects.
    /// </summary>
    /// <param name="audioName">
    /// The Audio Name of the ambient entry to play.
    /// </param>
    public void PlayAmbient(string audioName)
    {
        AudioEntry entry =
        System.Array.Find(ambient, sound => sound.audioName == audioName);

        if (entry == null || entry.clips == null || entry.clips.Length == 0)
        {
            Debug.LogWarning($"Ambient '{audioName}' was not found or has no clips.");
            return;
        }

        // Select one clip randomly from this Ambient entry.
        AudioClip selectedClip =
            entry.clips[Random.Range(0, entry.clips.Length)];

        // Assign the selected ambient clip to the dedicated AmbientSource.
        ambientSource.clip = selectedClip;

        // Apply this Ambient entry's individual volume.
        ambientSource.volume = entry.volume;

        // Use either the fixed pitch or a random pitch within
        // the AudioEntry's configured range.
        ambientSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        // Apply the looping setting defined for this Ambient entry.
        // Continuous ambience such as wind or crowd noise will
        // normally have Loop enabled.
        ambientSource.loop = entry.loop;

        // Apply the 2D / 3D spatial setting for this Ambient entry.
        ambientSource.spatialBlend = entry.spatialBlend;

        // Apply the distance settings used when Spatial Blend
        // makes this a 3D sound.
        ambientSource.minDistance = entry.minDistance;
        ambientSource.maxDistance = entry.maxDistance;

        // Start playback after all settings have been applied.
        ambientSource.PlayDelayed(entry.delay);
    }

    // 4 //
    /// <summary>
    /// Stops the currently playing ambient sound.
    ///
    /// This does not affect music or sound effects.
    /// </summary>
    public void StopAmbient()
    {
        ambientSource.Stop();
    }

    // 5 //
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
        if (entry.delay > 0f)
        {
            StartCoroutine(
                PlaySFXDelayed(selectedClip, entry.volume, entry.delay)
            );
        }
        else
        {
            sfxSource.PlayOneShot(selectedClip, entry.volume);
        }
    }

    // 6 //
    /// <summary>
    /// Waits for the requested delay and then plays the SFX.
    ///
    /// A coroutine is used because AudioSource.PlayOneShot()
    /// does not have its own delayed-play version.
    /// </summary>
    private IEnumerator PlaySFXDelayed(
        AudioClip clip,
        float volume,
        float delay)
    {
        yield return new WaitForSeconds(delay);

        sfxSource.PlayOneShot(clip, volume);
    }

    // 7 //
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
       
        // TEMPORARY TEST:
        // Press N to change to the second sandbox scene.
        // This lets us verify that AudioSystem survives the scene change.
        if (Keyboard.current != null &&
            Keyboard.current.nKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene("SGSandBoxAudioTestScene2");
        }

        // TEMPORARY TEST:
        // Press M to start the music through AudioManager.
        if (Keyboard.current != null &&
            Keyboard.current.mKey.wasPressedThisFrame)
        {
            Debug.Log("M pressed - trying to play TestMusic");
            PlayMusic("TestMusic");
        }

        // TEMPORARY TEST:
        // Press P to stop the currently playing music.
        if (Keyboard.current != null &&
            Keyboard.current.pKey.wasPressedThisFrame)
        {
            StopMusic();
        }

        // TEMPORARY TEST:
        // Press A to start the test ambient sound.
        if (Keyboard.current != null &&
            Keyboard.current.aKey.wasPressedThisFrame)
        {
            PlayAmbient("TestAmbient");
        }

        // TEMPORARY TEST:
        // Press O to stop the currently playing ambient sound.
        if (Keyboard.current != null &&
            Keyboard.current.oKey.wasPressedThisFrame)
        {
            StopAmbient();
        }

        if (Keyboard.current != null &&
         Keyboard.current.bKey.wasPressedThisFrame)
        {
            PlaySFX("camel");
        }
    }
}
