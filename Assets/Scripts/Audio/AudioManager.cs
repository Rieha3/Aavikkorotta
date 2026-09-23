using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ---------------------------------------------------------
    // SINGLETON
    // ---------------------------------------------------------

    public static AudioManager Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }


    // ---------------------------------------------------------
    // MUSIC
    // ---------------------------------------------------------

    [Header("MUSIC SOURCE")]
    public AudioSource musicSource;

    [Header("MUSIC")]
    public AudioEntry[] music;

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

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi SFX-poolliin.")]
    public int initialSfxPoolSize = 12;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    [Header("AMBIENT")]
    public AudioEntry[] ambient;

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi Ambient-poolliin.")]
    public int initialAmbientPoolSize = 6;

    private readonly List<AudioSource> ambientPool = new List<AudioSource>();

    private readonly Dictionary<string, AudioSource> activeAmbientSources =
        new Dictionary<string, AudioSource>();


    // ---------------------------------------------------------
    // INITIALIZATION
    // ---------------------------------------------------------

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

    private AudioSource CreatePooledSource(List<AudioSource> pool, string sourceName)
    {
        GameObject obj = new GameObject(sourceName);
        obj.transform.SetParent(transform);

        AudioSource source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;

        pool.Add(source);

        return source;
    }

    private AudioSource GetAvailableSource(List<AudioSource> pool, string poolName)
    {
        foreach (AudioSource source in pool)
        {
            if (!source.isPlaying)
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

    public void PlayMusic(string audioName)
    {
        AudioEntry entry = FindEntry(music, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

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

    // Pysäyttää musiikin välittömästi. Palauttaa volumen täyteen
    // varmuuden vuoksi, jos musiikki oli esim. kesken fade outin.
    public void StopMusic()
    {
        musicSource.Stop();
        musicSource.volume = 1f;
    }


    // ---------------------------------------------------------
    // MUSIC - fade in / fade out
    // ---------------------------------------------------------

    public void FadeInMusic(string audioName)
    {
        FadeInMusic(audioName, defaultMusicFadeDuration);
    }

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

        musicSource.volume = 0f;
        musicSource.Play();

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

    public void FadeOutMusic()
    {
        FadeOutMusic(defaultMusicFadeDuration);
    }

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

    private IEnumerator FadeOutMusicRoutine(float duration)
    {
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

        uiSource.PlayOneShot(clip, entry.volume);
    }


    // ---------------------------------------------------------
    // SFX
    // ---------------------------------------------------------

    public void PlaySFX(string audioName)
    {
        PlaySFXInternal(audioName, null);
    }

    public void PlaySFXAtPosition(string audioName, Vector3 position)
    {
        PlaySFXInternal(audioName, position);
    }

    private void PlaySFXInternal(string audioName, Vector3? worldPosition)
    {
        AudioEntry entry = FindEntry(soundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(sfxPool, "SFX");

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
    }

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
    }


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    public void PlayAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource existingSource))
        {
            if (existingSource != null && existingSource.isPlaying)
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

        activeAmbientSources[audioName] = source;
    }

    public void StopAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource source))
        {
            if (source != null)
            {
                source.Stop();
            }

            activeAmbientSources.Remove(audioName);
        }
    }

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

        activeAmbientSources.Clear();
    }


    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------

    private AudioEntry FindEntry(AudioEntry[] entries, string audioName)
    {
        AudioEntry entry = System.Array.Find(entries, e => e.audioName == audioName);

        if (entry == null)
        {
            Debug.LogWarning($"AudioManager: Ääntä '{audioName}' ei löytynyt.");
        }

        return entry;
    }

    private bool HasClips(AudioEntry entry, string audioName)
    {
        if (entry.clips == null || entry.clips.Length == 0)
        {
            Debug.LogWarning($"AudioManager: Äänellä '{audioName}' ei ole AudioClippejä.");
            return false;
        }

        return true;
    }


    // ---------------------------------------------------------
    // DEVELOPMENT TEST (poistetaan myöhemmin)
    // ---------------------------------------------------------

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
        {
            Debug.Log("AudioListener.pause = " + AudioListener.pause);
            Debug.Log("AudioListener.volume = " + AudioListener.volume);
            Debug.Log("Time.timeScale = " + Time.timeScale);
            PlaySFX("BirdFlock");
        }
    }
}