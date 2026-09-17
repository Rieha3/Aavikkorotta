using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keskitetty audiojärjestelmä.
///
/// Hallitsee:
/// - Music
/// - UI
/// - SFX
/// - Ambient
///
/// Kaikki äänten asetukset määritellään AudioEntryissä.
/// Pelin muu koodi käyttää vain AudioManageria.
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

    [Tooltip("Kuinka monta AudioSourcea luodaan alussa.")]
    public int initialSfxPoolSize = 8;

    private readonly List<AudioSource> sfxPool =
        new List<AudioSource>();

    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    [Header("AMBIENT")]
    public AudioEntry[] ambient;

    [Tooltip("Kuinka monta Ambient-sourcea luodaan alussa.")]
    public int initialAmbientPoolSize = 4;

    private readonly List<AudioSource> ambientPool =
        new List<AudioSource>();

    /// <summary>
    /// Pitää kirjaa aktiivisista ambienceista.
    /// Sama ambient ei voi käynnistyä kahdesti.
    /// Eri ambientit voivat soida samaan aikaan.
    /// </summary>
    private readonly Dictionary<string, AudioSource>
        activeAmbientSources =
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
            CreatePooledSource(
                sfxPool,
                $"SFX_Pooled_{i}");
        }

        for (int i = 0; i < initialAmbientPoolSize; i++)
        {
            CreatePooledSource(
                ambientPool,
                $"Ambient_Pooled_{i}");
        }
    }

    // ---------------------------------------------------------
    // POOL
    // ---------------------------------------------------------

    private AudioSource CreatePooledSource(
        List<AudioSource> pool,
        string sourceName)
    {
        GameObject obj =
            new GameObject(sourceName);

        obj.transform.SetParent(transform);

        AudioSource source =
            obj.AddComponent<AudioSource>();

        source.playOnAwake = false;

        pool.Add(source);

        return source;
    }

    private AudioSource GetAvailableSource(
        List<AudioSource> pool,
        string poolName)
    {
        foreach (AudioSource source in pool)
        {
            if (!source.isPlaying)
            {
                return source;
            }
        }

        Debug.Log(
            $"AudioManager: {poolName} pool täynnä. Luodaan uusi AudioSource.");

        return CreatePooledSource(
            pool,
            $"{poolName}_Extra_{pool.Count}");
    }

    // ---------------------------------------------------------
    // MUSIC
    // ---------------------------------------------------------

    public void PlayMusic(string audioName)
    {
        AudioEntry entry =
            FindEntry(music, audioName);

        if (entry == null ||
            !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip =
            entry.clips[
                Random.Range(0, entry.clips.Length)];

        musicSource.clip = clip;
        musicSource.volume = entry.volume;

        musicSource.pitch =
            entry.useRandomPitch
                ? Random.Range(
                    entry.minPitch,
                    entry.maxPitch)
                : entry.pitch;

        musicSource.loop = entry.loop;
        musicSource.outputAudioMixerGroup =
            entry.mixerGroup;

        if (entry.delay > 0f)
        {
            musicSource.PlayDelayed(entry.delay);
        }
        else
        {
            musicSource.Play();
        }
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }

    // ---------------------------------------------------------
    // UI
    // ---------------------------------------------------------

    public void PlayUI(string audioName)
    {
        AudioEntry entry =
            FindEntry(uiSoundEffects, audioName);

        if (entry == null ||
            !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip =
            entry.clips[
                Random.Range(0, entry.clips.Length)];

        uiSource.pitch =
            entry.useRandomPitch
                ? Random.Range(
                    entry.minPitch,
                    entry.maxPitch)
                : entry.pitch;

        uiSource.PlayOneShot(
            clip,
            entry.volume);
    }

    // ---------------------------------------------------------
    // SFX
    // ---------------------------------------------------------

    public void PlaySFX(string audioName)
    {
        PlaySFXInternal(
            audioName,
            null);
    }

    public void PlaySFXAtPosition(
        string audioName,
        Vector3 position)
    {
        PlaySFXInternal(
            audioName,
            position);
    }

    private void PlaySFXInternal(
        string audioName,
        Vector3? worldPosition)
    {
        Debug.Log("PlaySFXInternal: " + audioName);
        AudioEntry entry =
            FindEntry(soundEffects, audioName);

        if (entry == null ||
            !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip =
            entry.clips[
                Random.Range(0, entry.clips.Length)];

        AudioSource source =
            GetAvailableSource(
                sfxPool,
                "SFX");

        source.transform.position =
            worldPosition ?? transform.position;

        source.clip = clip;
        source.volume = entry.volume;

        source.pitch =
            entry.useRandomPitch
                ? Random.Range(
                    entry.minPitch,
                    entry.maxPitch)
                : entry.pitch;

        source.loop = entry.loop;

        source.spatialBlend =
            entry.spatialBlend;

        source.minDistance =
            entry.minDistance;

        source.maxDistance =
            entry.maxDistance;

        source.outputAudioMixerGroup =
            entry.mixerGroup;
        
        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }
    }

    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    public void PlayAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(
            audioName,
            out AudioSource existingSource))
        {
            if (existingSource != null &&
                existingSource.isPlaying)
            {
                return;
            }

            activeAmbientSources.Remove(audioName);
        }

        AudioEntry entry =
            FindEntry(ambient, audioName);

        if (entry == null ||
            !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip =
            entry.clips[
                Random.Range(0, entry.clips.Length)];

        AudioSource source =
            GetAvailableSource(
                ambientPool,
                "Ambient");

        source.clip = clip;
        source.volume = entry.volume;

        source.pitch =
            entry.useRandomPitch
                ? Random.Range(
                    entry.minPitch,
                    entry.maxPitch)
                : entry.pitch;

        source.loop = entry.loop;

        source.spatialBlend =
            entry.spatialBlend;

        source.minDistance =
            entry.minDistance;

        source.maxDistance =
            entry.maxDistance;

        source.outputAudioMixerGroup =
            entry.mixerGroup;

        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }

        activeAmbientSources[audioName] =
            source;
    }

    public void StopAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(
            audioName,
            out AudioSource source))
        {
            if (source != null)
            {
                source.Stop();
            }

            activeAmbientSources.Remove(audioName);
        }
    }

    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------

    private AudioEntry FindEntry(
        AudioEntry[] entries,
        string audioName)
    {
        AudioEntry entry =
            System.Array.Find(
                entries,
                e => e.audioName == audioName);

        if (entry == null)
        {
            Debug.LogWarning(
                $"AudioManager: Ääntä '{audioName}' ei löytynyt.");
        }

        return entry;
    }

    private bool HasClips(
        AudioEntry entry,
        string audioName)
    {
        if (entry.clips == null ||
            entry.clips.Length == 0)
        {
            Debug.LogWarning(
                $"AudioManager: Äänellä '{audioName}' ei ole AudioClippejä.");

            return false;
        }

        return true;
    }

    // ---------------------------------------------------------
    // DEVELOPMENT TEST
    // ---------------------------------------------------------

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.bKey.wasPressedThisFrame)
        {
            PlaySFX("BirdFlock");
        }
    }
}