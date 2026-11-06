using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// =====================================================================
// MUUTOKSET (5.11.2026)
//
// 1. PlaySFXAtPosition sai valinnaisen parametrin alertGuards (oletus true).
//    Sillä voi estää ääntä hälyttämästä vartijoita, esim. vartijan omat
//    askeleet. Vanhat kutsut (AudioTrigger, FootstepFoot) toimivat ennallaan.
// 2. PlaySFXInternal välittää alertGuards-tiedon eteenpäin ja kutsuu
//    MakeNoiseForGuardia vain, kun se on true.
// 3. PlaySFX (ilman sijaintia) ei enää tarkista vartijoiden kuulemista.
//    Ennen tarkistus tehtiin maailman nollapisteestä (0,0,0), mikä oli bugi.
// 4. Poistettu testitulosteet "AUDIO 1" ja "AUDIO 2", jotka tulostuivat
//    Consoleen jokaisella askeleella.
// 5. MakeNoiseForGuard(Vector3?) palaa heti, jos sijaintia ei ole.
//
// Kaikki muutoskohdat on merkitty koodiin kommentilla "MUUTOS".
// =====================================================================


/// <summary>
/// Keskitetty audiojärjestelmä.
///
/// Hallitsee:
/// - Music (mukaan lukien fade in / fade out)
/// - UI
/// - SFX
/// - Ambient
///
/// Kaikki äänten asetukset määritellään AudioEntryissä.
/// Pelin muu koodi käyttää vain AudioManageria, esim:
/// AudioManager.Instance.PlaySFX("Jump");
///
/// HUOM: SFX-äänet voivat hälyttää vartijat (ks. MakeNoiseForGuard
/// tiedoston lopussa). Äänen Max Distance on samalla matka, jolta
/// vartijat voivat kuulla sen.
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ---------------------------------------------------------
    // SINGLETON
    // ---------------------------------------------------------

    public static AudioManager Instance { get; private set; }
    // Main AudioMixer used to control the volume of
    // Music, Ambient, SFX and UI audio groups.
    public AudioMixer mainAudioMixer;



    // ---------------------------------------------------------
    // MUSIC
    // ---------------------------------------------------------

    [Header("MUSIC SOURCE")]
    public AudioSource musicSource;

    [Header("MUSIC")]
    public AudioEntry[] music;

    [Header("SCENE MUSIC")]
    [Tooltip("Scenen nimi -> musiikin nimi. Musiikki vaihtuu automaattisesti, kun kyseinen scene latautuu. Jos scene ei ole listassa, edellinen musiikki jatkuu.")]
    public SceneMusicEntry[] sceneMusic;

    [Header("SCENE AMBIENT")]
    [Tooltip("Scenen nimi -> ympäristöäänet. Kun kyseinen scene latautuu, listaamattomat ambientit pysäytetään ja listatut käynnistetään. Tyhjä lista pysäyttää kaikki ambientit. Jos scene ei ole listassa, ambientit jatkavat entisellään.")]
    public SceneAmbientEntry[] sceneAmbient;

    [Header("FADE SETTINGS")]
    [Tooltip("Oletuskesto musiikin fade in/out -efektille sekunteina.")]
    [SerializeField]
    private float defaultMusicFadeDuration = 2f;

    // Pitää kirjaa käynnissä olevasta fade-coroutinesta, jotta
    // kaksi fadea (esim. FadeIn ja FadeOut) ei voi pyöriä yhtä aikaa
    // ja aiheuttaa volumen "tärinää".
    private Coroutine activeMusicFadeCoroutine;


    // ---------------------------------------------------------
    // UI
    // ---------------------------------------------------------

    [Header("UI SOURCE")]
    public AudioSource uiSource;

    [Header("UI SOUNDS")]
    public AudioEntry[] uiSoundEffects;


    // ---------------------------------------------------------
    // SFX
    // ---------------------------------------------------------

    [Header("SOUND EFFECTS")]
    public AudioEntry[] soundEffects;

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi SFX-poolliin. Nosta (esim. 24), jos scenessä on useita vartijoita tai NPC:itä, joilla on askeläänet.")]
    [Min(0)]  //estää käyttäjävirheen negatiivinen arvo
    public int initialSfxPoolSize = 12;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    // Keeps track of SFX AudioSources that are reserved but may not yet
    // be playing, for example while waiting for PlayDelayed().
    private readonly HashSet<AudioSource> reservedSfxSources =
        new HashSet<AudioSource>();

    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    [Header("AMBIENT")]
    public AudioEntry[] ambient;

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi Ambient-poolliin.")]
    [Min(0)]  //estää käyttäjävirheen negatiivinen arvo
    public int initialAmbientPoolSize = 6;

    private readonly List<AudioSource> ambientPool = new List<AudioSource>();
    // Keeps track of Ambient AudioSources that are reserved but may not yet
    // be playing, for example while waiting for PlayDelayed().
    private readonly HashSet<AudioSource> reservedAmbientSources =
        new HashSet<AudioSource>();


    private readonly Dictionary<string, AudioSource> activeAmbientSources =
        new Dictionary<string, AudioSource>();



    // ======== METHODS ======== //
    //
    // 1.   private void    Awake()
    //      private void    OnSceneLoaded(Scene scene, LoadSceneMode mode)
    //      private void    ApplySceneMusic(string sceneName)
    //      private void    ApplySceneAmbient(string sceneName)
    //      private void    OnDestroy()
    // 2.   private void    Start()
    // 3.   private         AudioSource CreatePooledSource(List<AudioSource> pool, string sourceName)
    // 3.1  private AudioSource GetAvailableSource(List<AudioSource> pool, string poolName)
    // 4.   public void     PlayMusic(string audioName)
    // 4.1  public void     StopMusic()
    // 4.2  public void     SetMusicVolume / SetAmbientVolume / SetSFXVolume / SetUIVolume(float volume)
    // 5.   public void     FadeInMusic(string audioName)
    // 6.   public void     FadeInMusic(string audioName, float duration)
    // 7.   private IEnumerator FadeInMusicRoutine(string audioName, float duration)
    // 8.   public void     FadeOutMusic()
    // 8.1  public void     FadeOutMusic(float duration)
    // 9.   private IEnumerator FadeOutMusicRoutine(float duration)
    // 10.  public void     PlayUI(string audioName)
    // 11.  public void     PlaySFX(string audioName)
    // 11.1 public void     PlaySFXAtPosition(string audioName, Vector3 position, bool alertGuards = true)   (MUUTOS)
    // 11.1.1 public AudioSource PlaySFXAttached(string audioName, Transform target)
    // 11.2 private void    PlaySFXInternal(string audioName, Vector3? worldPosition, bool alertGuards)       (MUUTOS)
    // 11.2.1 private AudioSource PlaySFXAttachedInternal(string audioName, Transform target)
    // 11.2.2 private IEnumerator FollowSfxTarget(AudioSource source, Transform target, float delay)
    // 12.  private IEnumerator ReleaseSfxSourceWhenFinished(AudioSource source, float delay)
    // 13.  public void     StopAllSFX()
    // 13.1 public void     StopSFXSource(AudioSource source, AudioClip expectedClip, float fadeTime = 0f)
    // 13.2 private IEnumerator FadeOutAndStopSfx(AudioSource source, AudioClip expectedClip, float duration)
    // 14.  public void     PlayAmbient(string audioName)
    // 14.1 private IEnumerator ReleaseAmbientSourceWhenFinished(string audioName, AudioSource source, float delay)
    // 15.  public void     StopAmbient(string audioName)
    // 16.  public void     StopAllAmbient()
    // 17.  private AudioEntry FindEntry(AudioEntry[] entries, string audioName)
    // 18.  private bool    HasClips(AudioEntry entry, string audioName)
    // 18.1 private void    OnValidate()
    // 18.2 private void    ValidateEntries(AudioEntry[] entries)
    // 19.  private static void MakeNoiseForGuard(Transform target, AudioSource source)
    // 19.1 private static void MakeNoiseForGuard(Vector3? position, AudioSource source)              (MUUTOS)
    //
    // ======== METHODS ======== //

    // 1 //
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Kuunnellaan scenen vaihtumista, jotta scenekohtainen musiikki
            // voidaan käynnistää automaattisesti.
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    // Kutsutaan automaattisesti aina, kun uusi scene on latautunut.
    // Hoitaa scenekohtaisen musiikin ja ympäristöäänet.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneMusic(scene.name);
        ApplySceneAmbient(scene.name);
    }

    // Etsii sceneMusic-listasta scenen nimeä vastaavan musiikin ja soittaa sen.
    private void ApplySceneMusic(string sceneName)
    {
        if (sceneMusic == null || musicSource == null)
        {
            return;
        }

        foreach (SceneMusicEntry entry in sceneMusic)
        {
            if (entry != null && entry.sceneName == sceneName)
            {
                PlayMusic(entry.musicName);
                return;
            }
        }
    }

    // Etsii sceneAmbient-listasta scenen nimeä vastaavat ympäristöäänet.
    // Pysäyttää ambientit, jotka eivät kuulu uuteen sceneen, ja käynnistää
    // listatut. Jo soivaa ambienttia ei käynnistetä uudelleen.
    private void ApplySceneAmbient(string sceneName)
    {
        if (sceneAmbient == null)
        {
            return;
        }

        foreach (SceneAmbientEntry entry in sceneAmbient)
        {
            if (entry == null || entry.sceneName != sceneName)
            {
                continue;
            }

            string[] wanted = entry.ambientNames ?? new string[0];

            // Pysäytetään ambientit, joita uusi scene ei halua.
            // Kopioidaan avaimet ensin, koska StopAmbient muokkaa sanakirjaa.
            List<string> playingNames =
                new List<string>(activeAmbientSources.Keys);

            foreach (string playingName in playingNames)
            {
                if (System.Array.IndexOf(wanted, playingName) < 0)
                {
                    StopAmbient(playingName);
                }
            }

            // Käynnistetään uuden scenen ambientit.
            foreach (string ambientName in wanted)
            {
                if (!string.IsNullOrEmpty(ambientName))
                {
                    PlayAmbient(ambientName);
                }
            }

            return;
        }
    }

    // Poistetaan kuuntelija, kun AudioManager tuhoutuu.
    // Tuplakappale (joka tuhoaa itsensä Awakessa) ei ole koskaan
    // tilannut kuuntelijaa, joten se ei saa poistaa oikean managerin tilausta.
    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    // ---------------------------------------------------------
    // INITIALIZATION
    // ---------------------------------------------------------

    // 2 //
    private void Start()
    {
        if (musicSource == null)
        {
            Debug.LogError("AudioManager: Music Source puuttuu.");
        }

        if (uiSource == null)
        {
            Debug.LogError("AudioManager: UI Source puuttuu.");
        }

        for (int i = 0; i < initialSfxPoolSize; i++)
        {
            CreatePooledSource(sfxPool, $"SFX_Pooled_{i}");
        }

        for (int i = 0; i < initialAmbientPoolSize; i++)
        {
            CreatePooledSource(ambientPool, $"Ambient_Pooled_{i}");
        }
    }


    // ---------------------------------------------------------
    // POOL
    // ---------------------------------------------------------

    // 3 //
    private AudioSource CreatePooledSource(List<AudioSource> pool, string sourceName)
    {
        GameObject obj = new GameObject(sourceName);
        obj.transform.SetParent(transform);

        // Start the pooled AudioSource at the AudioManager's position.
        // Individual 3D sounds can move it to their required world position later.
        obj.transform.localPosition = Vector3.zero;

        AudioSource source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;

        pool.Add(source);

        return source;
    }

    // 3.1 //
    private AudioSource GetAvailableSource(List<AudioSource> pool, string poolName)
    {
        foreach (AudioSource source in pool)
        {
            if (!source.isPlaying &&
             !reservedSfxSources.Contains(source) &&
             !reservedAmbientSources.Contains(source))
            {
                return source;
            }
        }

        Debug.Log($"AudioManager: {poolName} pool täynnä. Luodaan uusi AudioSource.");

        return CreatePooledSource(pool, $"{poolName}_Extra_{pool.Count}");
    }


    // ---------------------------------------------------------
    // MUSIC - normaali soitto ilman fadea
    // ---------------------------------------------------------
    // 4 //
    public void PlayMusic(string audioName)
    {
        AudioEntry entry = FindEntry(music, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        // If this exact music clip is already playing,
        // do not restart it from the beginning.
        if (musicSource.isPlaying && musicSource.clip == clip)
        {
            return;
        }
        musicSource.clip = clip;
        musicSource.volume = entry.volume;

        musicSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        musicSource.loop = entry.loop;
        musicSource.outputAudioMixerGroup = entry.mixerGroup;

        if (entry.delay > 0f)
        {
            musicSource.PlayDelayed(entry.delay);
        }
        else
        {
            musicSource.Play();
        }
    }

    // 4.1 //
    // Pysäyttää musiikin välittömästi. Palauttaa volumen täyteen
    // varmuuden vuoksi, jos musiikki oli esim. kesken fade outin.
    public void StopMusic()
    {
        musicSource.Stop();
        musicSource.volume = 1f;
    }

    // 4.2 //
    /// <summary>
    /// Sets the Music mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// AudioMixer volume uses decibels, so the linear slider value
    /// is converted to a logarithmic decibel value.
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("musicVolume", decibels);
    }

    /// <summary>
    /// Sets the Ambient mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// The value is converted to decibels for the AudioMixer.
    /// </summary>
    public void SetAmbientVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("ambientVolume", decibels);
    }

    /// <summary>
    /// Sets the SFX mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// The value is converted to decibels for the AudioMixer.
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("sfxVolume", decibels);
    }

    /// <summary>
    /// Sets the UI mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// The value is converted to decibels for the AudioMixer.
    /// </summary>
    public void SetUIVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("uiVolume", decibels);
    }

    // ---------------------------------------------------------
    // MUSIC - fade in / fade out
    // ---------------------------------------------------------

    // 5 //
    public void FadeInMusic(string audioName)
    {
        FadeInMusic(audioName, defaultMusicFadeDuration);
    }

    // 6 //
    // Käynnistää musiikin pehmeästi voimistuen. Jos toinen fade
    // (in tai out) on jo käynnissä, se keskeytetään ensin, jotta
    // vain yksi fade vaikuttaa volumeen kerrallaan.
    public void FadeInMusic(string audioName, float duration)
    {
        if (activeMusicFadeCoroutine != null)
        {
            StopCoroutine(activeMusicFadeCoroutine);
        }

        activeMusicFadeCoroutine =
            StartCoroutine(FadeInMusicRoutine(audioName, duration));
    }

    // 7 //
    private IEnumerator FadeInMusicRoutine(string audioName, float duration)
    {
        AudioEntry entry = FindEntry(music, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            activeMusicFadeCoroutine = null;
            yield break;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        musicSource.clip = clip;
        musicSource.loop = entry.loop;

        musicSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        musicSource.outputAudioMixerGroup = entry.mixerGroup;

        float targetVolume = entry.volume;
        // If the fade duration is zero or negative,
        // use the target volume immediately instead of calculating a fade.
        if (duration <= 0f)
        {
            musicSource.volume = targetVolume;

            if (entry.delay > 0f)
            {
                musicSource.PlayDelayed(entry.delay);
            }
            else
            {
                musicSource.Play();
            }

            activeMusicFadeCoroutine = null;
            yield break;
        }
        musicSource.volume = 0f;

        if (entry.delay > 0f)
        {
            musicSource.PlayDelayed(entry.delay);
        }
        else
        {
            musicSource.Play();
        }

        // Wait for the delayed start before beginning the fade.
        // This ensures that the fade starts when the music actually starts.
        if (entry.delay > 0f)
        {
            yield return new WaitForSeconds(entry.delay);
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(0f, targetVolume, timer / duration);
            yield return null;
        }

        musicSource.volume = targetVolume;

        // Fade on valmis, ei enää käynnissä olevaa coroutinea.
        activeMusicFadeCoroutine = null;
    }

    // 8 //
    public void FadeOutMusic()
    {
        FadeOutMusic(defaultMusicFadeDuration);
    }

    // 8.1 //
    // Hiljentää musiikin pehmeästi ja pysäyttää sen lopuksi.
    // Sama suojaus kuin FadeInissä: keskeyttää edellisen fadein/outin.
    public void FadeOutMusic(float duration)
    {
        if (activeMusicFadeCoroutine != null)
        {
            StopCoroutine(activeMusicFadeCoroutine);
        }

        activeMusicFadeCoroutine = StartCoroutine(FadeOutMusicRoutine(duration));
    }

    // 9 //
    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        // If the fade duration is zero or negative,
        // stop the music immediately instead of calculating a fade.
        if (duration <= 0f)
        {
            musicSource.volume = 0f;
            musicSource.Stop();

            activeMusicFadeCoroutine = null;
            yield break;
        }

        float startVolume = musicSource.volume;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, timer / duration);
            yield return null;
        }

        musicSource.volume = 0f;
        musicSource.Stop();

        activeMusicFadeCoroutine = null;
    }


    // ---------------------------------------------------------
    // UI
    // ---------------------------------------------------------

    // 10 //
    public void PlayUI(string audioName)
    {
        AudioEntry entry = FindEntry(uiSoundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        uiSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        // Route this UI sound through the AudioMixerGroup
        // assigned to its AudioEntry.
        uiSource.outputAudioMixerGroup = entry.mixerGroup;

        // UI sounds do not need to overlap.
        // A new UI sound replaces any UI sound currently playing.
        uiSource.clip = clip;
        uiSource.volume = entry.volume;
        uiSource.Play();
    }


    // ---------------------------------------------------------
    // SFX
    // ---------------------------------------------------------

    // 11 //
    // Soittaa SFX-äänen AudioManagerin omasta sijainnista.
    // MUUTOS: alertGuards = false. Äänellä ei ole paikkaa pelimaailmassa,
    // joten vartijoiden kuulemista ei tarkisteta. Aiemmin tarkistus tehtiin
    // maailman nollapisteestä (0,0,0), mikä oli virhe.
    public void PlaySFX(string audioName)
    {
        PlaySFXInternal(audioName, null, false);
    }

    // 11.1 //
    // Soittaa SFX-äänen annetusta sijainnista (3D-ääni).
    //
    // MUUTOS: uusi valinnainen parametri alertGuards (oletus true).
    //   true  = ääni voi hälyttää vartijat, jos pelaaja on äänen lähellä
    //           (pelaajan askeleet, ruukun hajoaminen jne.)
    //   false = ääni ei koskaan hälytä vartijoita
    //           (vartijoiden ja NPC:iden omat askeleet)
    // Vanhat kutsut kahdella parametrilla toimivat kuten ennenkin.
    //
    // MUUTOS: poistettu testituloste Debug.Log("AUDIO 1").
    public void PlaySFXAtPosition(string audioName, Vector3 position, bool alertGuards = true)
    {
        PlaySFXInternal(audioName, position, alertGuards);
    }

    // 11.1.1 //
    /// <summary>
    /// Plays an SFX that follows a Transform while the sound is active.
    /// Useful for moving sound sources such as vehicles, animals or projectiles.
    ///
    /// Hälyttää vartijat vain, jos target kuuluu pelaajaan (root-objektin tagi Player).
    /// Vartijoiden ja NPC:iden omat äänet (esim. miekanlyönti StateSoundilla)
    /// eivät siis hälytä ketään.
    /// </summary>
    // MUUTOS: poistettu testituloste Debug.Log("AUDIO 2").
    public AudioSource PlaySFXAttached(string audioName, Transform target)
    {
        return PlaySFXAttachedInternal(audioName, target);
    }

    // 11.2 //
    // MUUTOS: uusi parametri alertGuards. Ks. PlaySFXAtPosition.
    private void PlaySFXInternal(string audioName, Vector3? worldPosition, bool alertGuards)
    {
        AudioEntry entry = FindEntry(soundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(sfxPool, "SFX");
        // Reserve this AudioSource immediately.
        // This prevents the pool from giving the same source to another
        // sound while this one is waiting for a delayed start.
        reservedSfxSources.Add(source);
        source.transform.position = worldPosition ?? transform.position;



        source.clip = clip;
        source.volume = entry.volume;

        source.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        source.loop = entry.loop;
        source.spatialBlend = entry.spatialBlend;
        source.minDistance = entry.minDistance;
        source.maxDistance = entry.maxDistance;
        source.outputAudioMixerGroup = entry.mixerGroup;

        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }
        // Keep this AudioSource reserved until both the possible delay
        // and the actual playback have finished.
        StartCoroutine(
            ReleaseSfxSourceWhenFinished(source, entry.delay)
        );

        // MUUTOS: vartijoiden kuuleminen tarkistetaan vain, kun alertGuards on true.
        if (alertGuards)
        {
            MakeNoiseForGuard(worldPosition, source);
        }
    }

    // 11.2.1 //
    /// <summary>
    /// Prepares an SFX for playback from a moving Transform.
    /// The AudioSource will later be kept at the target's position
    /// for as long as the sound is active.
    /// </summary>
    private AudioSource PlaySFXAttachedInternal(string audioName, Transform target)
    {
        if (target == null)
        {
            Debug.LogWarning(
                $"AudioManager: Cannot play '{audioName}' because the target Transform is null."
            );

            return null;
        }

        AudioEntry entry = FindEntry(soundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return null;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(sfxPool, "SFX");

        // Reserve this AudioSource immediately so that another SFX
        // cannot use it while this attached sound is active.
        reservedSfxSources.Add(source);

        // Start the AudioSource at the target's current world position.
        source.transform.position = target.position;


        source.clip = clip;
        source.volume = entry.volume;

        source.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        source.loop = entry.loop;
        source.spatialBlend = entry.spatialBlend;
        source.minDistance = entry.minDistance;
        source.maxDistance = entry.maxDistance;
        source.outputAudioMixerGroup = entry.mixerGroup;

        // Start playback immediately or after the configured delay.
        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }

        // Keep the AudioSource at the moving target's position
        // while the sound is active.
        StartCoroutine(
            FollowSfxTarget(source, target, entry.delay)
        );

        // Palautetaan soiva AudioSource, jotta kutsuja voi pysäyttää äänen
        // myöhemmin (StopSFXSource), esim. kun animaatiotila loppuu.

        MakeNoiseForGuard(target, source);
        return source;
    }

    // 11.2.2 //
    /// <summary>
    /// Keeps a pooled SFX AudioSource at the position of a moving target
    /// while waiting for a possible delay and while the sound is playing.
    ///
    /// When playback has finished, the AudioSource is released back
    /// to the SFX pool.
    /// </summary>
    private IEnumerator FollowSfxTarget(
        AudioSource source,
        Transform target,
        float delay)
    {
        // Follow the target during a possible playback delay.
        float delayTimer = 0f;

        while (delayTimer < delay)
        {
            if (source == null)
            {
                yield break;
            }

            // If StopAllSFX() has cancelled this sound,
            // stop following the target and end this coroutine.
            if (!reservedSfxSources.Contains(source))
            {
                yield break;
            }

            if (target != null)
            {
                source.transform.position = target.position;
            }

            delayTimer += Time.deltaTime;
            yield return null;
        }

        // Continue following the target while the sound is playing.
        while (source != null &&
           source.isPlaying &&
           reservedSfxSources.Contains(source))
        {
            if (target != null)
            {
                source.transform.position = target.position;
            }

            yield return null;
        }

        // Playback has finished, so this AudioSource can be reused.
        if (source != null)
        {
            reservedSfxSources.Remove(source);
        }
    }

    // 12 //
    /// <summary>
    /// Keeps an SFX AudioSource reserved while it is waiting for a delayed
    /// start and while the sound itself is playing.
    ///
    /// When both the delay and playback have finished, the AudioSource
    /// is released back to the pool for reuse.
    /// </summary>
    private IEnumerator ReleaseSfxSourceWhenFinished(
        AudioSource source,
        float delay)
    {
        // During the delay, check every frame whether this AudioSource
        // is still reserved. This allows StopAllSFX() to interrupt
        // delayed sounds without waiting for the full delay.
        float delayTimer = 0f;

        while (delayTimer < delay)
        {
            if (source == null)
            {
                yield break;
            }

            // If StopAllSFX() has stopped this delayed sound,
            // release the source immediately.
            if (!reservedSfxSources.Contains(source))
            {
                yield break;
            }

            delayTimer += Time.deltaTime;
            yield return null;
        }

        // After the delay, wait until the actual sound has finished.
        yield return new WaitWhile(
            () => source != null && source.isPlaying
        );

        // The delayed start and playback are both finished.
        // The AudioSource can now be reused by the pool.
        if (source != null)
        {
            reservedSfxSources.Remove(source);
        }
    }

    // 13 //
    // Pysäyttää kaikki tällä hetkellä soivat SFX-äänet kerralla.
    // Hyödyllinen esim. pause-tilanteessa.
    public void StopAllSFX()
    {
        foreach (AudioSource source in sfxPool)
        {
            if (source != null)
            {
                source.Stop();
            }
        }

        // All SFX AudioSources have now been stopped.
        // Removing the reservations also tells delayed SFX coroutines
        // that their playback has been cancelled.
        reservedSfxSources.Clear();
    }

    // 13.1 //
    /// <summary>
    /// Pysäyttää yhden PlaySFXAttached-kutsun palauttaman äänen, valinnaisesti häivyttäen.
    ///
    /// expectedClip suojaa tilanteelta, jossa ääni on ehtinyt loppua itsestään ja
    /// poolin AudioSource on jo annettu toiselle äänelle. Silloin mitään ei pysäytetä.
    /// </summary>
    public void StopSFXSource(AudioSource source, AudioClip expectedClip, float fadeTime = 0f)
    {
        if (source == null)
        {
            return;
        }

        // Ääni on jo loppunut tai lähde soittaa nyt jotain muuta.
        if (!source.isPlaying || source.clip != expectedClip)
        {
            return;
        }

        if (fadeTime <= 0f)
        {
            source.Stop();
            return;
        }

        StartCoroutine(FadeOutAndStopSfx(source, expectedClip, fadeTime));
    }

    // 13.2 //
    private IEnumerator FadeOutAndStopSfx(
        AudioSource source,
        AudioClip expectedClip,
        float duration)
    {
        float startVolume = source.volume;
        float timer = 0f;

        while (timer < duration)
        {
            // Ääni loppui itsestään, se pysäytettiin muualla tai lähde otettiin
            // toiseen käyttöön. Ei kosketa enää.
            if (source == null || !source.isPlaying || source.clip != expectedClip)
            {
                yield break;
            }

            timer += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, timer / duration);
            yield return null;
        }

        if (source != null && source.clip == expectedClip)
        {
            source.Stop();
        }
    }


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------
    // 14 //
    public void PlayAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource existingSource))
        {
            if (existingSource != null &&
        (existingSource.isPlaying ||
        reservedAmbientSources.Contains(existingSource)))
            {
                return;
            }

            activeAmbientSources.Remove(audioName);
        }

        AudioEntry entry = FindEntry(ambient, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(ambientPool, "Ambient");

        // Reserve this AudioSource immediately.
        // This prevents another Ambient sound from reusing it
        // while it is waiting for a delayed start.
        reservedAmbientSources.Add(source);

        source.clip = clip;
        source.volume = entry.volume;

        source.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        source.loop = entry.loop;
        source.spatialBlend = entry.spatialBlend;
        source.minDistance = entry.minDistance;
        source.maxDistance = entry.maxDistance;
        source.outputAudioMixerGroup = entry.mixerGroup;

        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }

        // Keep this AudioSource reserved until both the possible delay
        // and the actual playback have finished.
        StartCoroutine(
        ReleaseAmbientSourceWhenFinished(audioName, source, entry.delay)
        );

        activeAmbientSources[audioName] = source;
    }

    // 14.1 //
    /// <summary>
    /// Releases an Ambient AudioSource back to the pool
    /// after its possible delay and playback have finished.
    /// Looping Ambient sounds remain reserved until they are stopped.
    /// </summary>
    private IEnumerator ReleaseAmbientSourceWhenFinished(
    string audioName,
    AudioSource source,
    float delay)
    {
        // Keep the source reserved during the delayed start.
        // During the delay, keep checking whether this Ambient
        // is still reserved. This allows StopAmbient() or
        // StopAllAmbient() to cancel delayed playback immediately.
        float delayTimer = 0f;

        while (delayTimer < delay)
        {
            if (source == null)
            {
                yield break;
            }

            // If the reservation has been removed,
            // this Ambient has been cancelled.
            if (!reservedAmbientSources.Contains(source))
            {
                yield break;
            }

            delayTimer += Time.deltaTime;
            yield return null;
        }

        // A looping Ambient sound must remain reserved
        // for as long as it is playing.
        // Keep the source reserved while the Ambient sound is playing.
        // If its reservation is removed manually, stop waiting immediately.
        yield return new WaitWhile(
            () => source != null &&
                  source.isPlaying &&
                  reservedAmbientSources.Contains(source)
        );

        // Playback has finished, so the source can be reused.
        if (source != null)
        {
            reservedAmbientSources.Remove(source);
        }

        // Remove this Ambient from the active dictionary,
        // but only if the dictionary still points to this same AudioSource.
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource activeSource) &&
            activeSource == source)
        {
            activeAmbientSources.Remove(audioName);
        }
    }

    // 15 //
    public void StopAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource source))
        {
            if (source != null)
            {
                source.Stop();

                // The Ambient sound was stopped manually,
                // so its AudioSource no longer needs to stay reserved.
                reservedAmbientSources.Remove(source);
            }

            activeAmbientSources.Remove(audioName);
        }
    }

    // 16 //
    // Pysäyttää kaikki Ambient-äänet kerralla, esim. scenen
    // vaihtuessa tai pause-tilanteessa.
    public void StopAllAmbient()
    {
        foreach (AudioSource source in ambientPool)
        {
            if (source != null)
            {
                source.Stop();
            }
        }

        // All Ambient sounds have been stopped,
        // so none of their AudioSources need to remain reserved.
        reservedAmbientSources.Clear();

        activeAmbientSources.Clear();
    }


    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------
    // 17 //
    private AudioEntry FindEntry(AudioEntry[] entries, string audioName)
    {
        AudioEntry entry = System.Array.Find(entries, e => e.audioName == audioName);

        if (entry == null)
        {
            Debug.LogWarning($"AudioManager: Ääntä '{audioName}' ei löytynyt.");
        }

        return entry;
    }

    // 18 //
    private bool HasClips(AudioEntry entry, string audioName)
    {
        if (entry.clips == null || entry.clips.Length == 0)
        {
            Debug.LogWarning($"AudioManager: Äänellä '{audioName}' ei ole AudioClippejä.");
            return false;
        }

        return true;
    }

    // 18.1 //
    /// <summary>
    /// Unity calls this automatically in the Editor when values
    /// are changed in the Inspector.
    /// </summary>
    private void OnValidate()
    {
        ValidateEntries(music);
        ValidateEntries(soundEffects);
        ValidateEntries(ambient);
        ValidateEntries(uiSoundEffects);
    }

    // 18.2 //
    /// <summary>
    /// Validates the settings of every AudioEntry in the given array.
    /// </summary>
    private void ValidateEntries(AudioEntry[] entries)
    {
        if (entries == null)
        {
            return;
        }

        foreach (AudioEntry entry in entries)
        {
            if (entry == null)
            {
                continue;
            }

            // Minimum pitch cannot be greater than maximum pitch.
            if (entry.minPitch > entry.maxPitch)
            {
                entry.maxPitch = entry.minPitch;
            }

            // Maximum 3D distance cannot be smaller than minimum distance.
            if (entry.maxDistance < entry.minDistance)
            {
                entry.maxDistance = entry.minDistance;
            }
        }
    }


    // ---------------------------------------------------------
    // VARTIJOIDEN KUULEMINEN
    // ---------------------------------------------------------
    // Näillä AudioManager kertoo vartijoille (Hearing-komponentti),
    // että ne kuulivat pelaajan aiheuttaman äänen. Kuulomatka on
    // äänen Max Distance AudioManagerin listassa.
    //
    // Vartijan reaktio (mitä vartija tekee kuultuaan) on Hearing.cs:n
    // PlayerHeard-metodissa, ei tässä tiedostossa.

    // 19 //
    // Käytetään PlaySFXAttachedin kanssa (esim. StateSound).
    // Hälyttää vain, jos ääni kuuluu pelaajalle (root-objektin tagi Player).
    private static void MakeNoiseForGuard(Transform target, AudioSource source)
    {
        if (target.root.gameObject.CompareTag("Player"))
        {
            Collider[] colliders = Physics.OverlapSphere(target.position, source.maxDistance, LayerMask.GetMask("Guard", "Civilian"));

            foreach (var vartijaCollider in colliders)
            {
                if (vartijaCollider.TryGetComponent<Hearing>(out Hearing hearing))
                {
                    hearing.PlayerHeard(source);
                }
            }
        }
    }

    // 19.1 //
    // Käytetään PlaySFXAtPositionin kanssa (askeleet, AudioTrigger).
    // Hälyttää äänen Max Distance -säteellä olevat vartijat, jos myös
    // pelaaja on saman säteen sisällä.
    private static void MakeNoiseForGuard(Vector3? position, AudioSource source)
    {
        // MUUTOS: ilman sijaintia ei tarkisteta mitään. Aiemmin käytettiin
        // maailman nollapistettä (0,0,0), mikä antoi vääriä hälytyksiä.
        if (position == null)
        {
            return;
        }

        Vector3 pos = (Vector3)position;

        Collider[] colliders = Physics.OverlapSphere(pos, source.maxDistance, LayerMask.GetMask("Player"));

        if (colliders.Length != 0)
        {
            Collider[] guardColliders = Physics.OverlapSphere(pos, source.maxDistance, LayerMask.GetMask("Guard", "Civilian"));

            foreach (var vartijaCollider in guardColliders)
            {
                if (vartijaCollider.TryGetComponent<Hearing>(out Hearing hearing))
                {
                    hearing.PlayerHeard(source);
                }
            }
        }
    }

}


/// <summary>
/// Yhdistää scenen nimen musiikin nimeen.
/// Käytetään AudioManagerin sceneMusic-listassa.
/// </summary>
[System.Serializable]
public class SceneMusicEntry
{
    public string sceneName;
    public string musicName;
}


/// <summary>
/// Yhdistää scenen nimen ympäristöääniin.
/// Käytetään AudioManagerin sceneAmbient-listassa.
/// </summary>
[System.Serializable]
public class SceneAmbientEntry
{
    public string sceneName;
    public string[] ambientNames;
}