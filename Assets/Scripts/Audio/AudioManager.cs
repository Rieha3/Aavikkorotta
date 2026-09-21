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

    // Staattinen viittaus ainoaan AudioManager-instanssiin.
    // Muu koodi käyttää tätä: AudioManager.Instance.PlaySFX(...)
    public static AudioManager Instance;

    private void Awake()
    {
        // Jos instanssia ei vielä ole, tästä tulee se virallinen.
        if (Instance == null)
        {
            Instance = this;

            // Säilyy hengissä myös kun scene vaihtuu.
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            // Jos instanssi on jo olemassa, tämä on ylimääräinen
            // kopio (esim. vahinko tai toisesta scenestä) - tuhotaan se.
            Destroy(gameObject);
            return;
        }
    }


    // ---------------------------------------------------------
    // MUSIC
    // ---------------------------------------------------------

    [Header("MUSIC SOURCE")]
    // AudioSource jota käytetään musiikin toistamiseen.
    // Aseta Output-kenttä Inspectorissa Music-Mixer Groupiin.
    public AudioSource musicSource;

    [Header("MUSIC")]
    // Kaikki pelin musiikkikappaleet AudioEntry-muodossa.
    public AudioEntry[] music;

    [Header("FADE SETTINGS")]
    [Tooltip("Oletuskesto musiikin fade in/out -efektille sekunteina.")]
    [SerializeField]
    private float defaultMusicFadeDuration = 2f;


    // ---------------------------------------------------------
    // UI
    // ---------------------------------------------------------

    [Header("UI SOURCE")]
    // AudioSource jota käytetään UI-äänille (esim. nappien klikkaus).
    // Aseta Output-kenttä Inspectorissa UI-Mixer Groupiin.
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

    // Lista kaikista SFX-äänille varatuista AudioSourceista.
    // Poolin ansiosta useampi SFX voi soida täysin samanaikaisesti.
    private readonly List<AudioSource> sfxPool = new List<AudioSource>();


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    [Header("AMBIENT")]
    public AudioEntry[] ambient;

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi Ambient-poolliin.")]
    public int initialAmbientPoolSize = 6;

    private readonly List<AudioSource> ambientPool = new List<AudioSource>();

    // Pitää kirjaa siitä, mikä AudioSource soittaa mitäkin ambient-ääntä
    // nimen perusteella. Sama ambient ei voi käynnistyä kahdesti päällekkäin,
    // mutta eri ambientit (esim. tuuli ja torin hälinä) voivat soida yhtä aikaa.
    private readonly Dictionary<string, AudioSource> activeAmbientSources =
        new Dictionary<string, AudioSource>();


    // ---------------------------------------------------------
    // INITIALIZATION
    // ---------------------------------------------------------

    private void Start()
    {
        // Varmistetaan, että tärkeimmät kentät on täytetty Inspectorista.
        if (musicSource == null)
        {
            Debug.LogError("AudioManager: Music Source puuttuu.");
        }

        if (uiSource == null)
        {
            Debug.LogError("AudioManager: UI Source puuttuu.");
        }

        // Luodaan valmiiksi haluttu määrä AudioSourceja molempiin pooleihin.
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
    // POOL - apumetodit AudioSourcejen luontiin ja hakuun
    // ---------------------------------------------------------

    // Luo uuden lapsi-GameObjectin jossa on AudioSource, ja lisää sen
    // annettuun pooliin (joko sfxPool tai ambientPool).
    private AudioSource CreatePooledSource(List<AudioSource> pool, string sourceName)
    {
        GameObject obj = new GameObject(sourceName);
        obj.transform.SetParent(transform);

        AudioSource source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;

        pool.Add(source);

        return source;
    }

    // Etsii poolista AudioSourcen joka ei soita mitään juuri nyt.
    // Jos kaikki ovat varattuja, luodaan uusi ettei ääni jää soimatta.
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

    public void StopMusic()
    {
        musicSource.Stop();
    }


    // ---------------------------------------------------------
    // MUSIC - fade in (pehmeä voimistuminen)
    // ---------------------------------------------------------

    // Käynnistää musiikin käyttäen Inspectorin oletusfaden pituutta.
    public void FadeInMusic(string audioName)
    {
        FadeInMusic(audioName, defaultMusicFadeDuration);
    }

    // Käynnistää musiikin käyttäen annettua fade-aikaa sekunteina.
    public void FadeInMusic(string audioName, float duration)
    {
        StartCoroutine(FadeInMusicRoutine(audioName, duration));
    }

    private IEnumerator FadeInMusicRoutine(string audioName, float duration)
    {
        AudioEntry entry = FindEntry(music, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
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

        // Aloitetaan äänettömästä, jotta voidaan liu'uttaa ylöspäin.
        musicSource.volume = 0f;
        musicSource.Play();

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            musicSource.volume = Mathf.Lerp(0f, targetVolume, timer / duration);

            // Odottaa yhden ruudunpäivityksen ja jatkaa sitten tästä kohdasta.
            yield return null;
        }

        // Varmistetaan että volume on tasan oikea lopuksi
        // (Lerp voi jäädä hieman vajaaksi pyöristysvirheiden takia).
        musicSource.volume = targetVolume;
    }


    // ---------------------------------------------------------
    // MUSIC - fade out (pehmeä hiljentyminen ja pysäytys)
    // ---------------------------------------------------------

    // Hiljentää musiikin käyttäen Inspectorin oletusfaden pituutta.
    public void FadeOutMusic()
    {
        FadeOutMusic(defaultMusicFadeDuration);
    }

    // Hiljentää musiikin annetussa ajassa ja pysäyttää sen lopuksi.
    public void FadeOutMusic(float duration)
    {
        StartCoroutine(FadeOutMusicRoutine(duration));
    }

    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        // Tallennetaan volume mistä lähdetään pienentämään
        // (esim. jos musiikki soi tällä hetkellä 0.8 voimakkuudella).
        float startVolume = musicSource.volume;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            musicSource.volume = Mathf.Lerp(startVolume, 0f, timer / duration);

            yield return null;
        }

        // Varmistetaan että volume on tasan nolla, ja pysäytetään soitto.
        musicSource.volume = 0f;
        musicSource.Stop();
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

    // Soittaa ääniefektin AudioManagerin omasta sijainnista.
    public void PlaySFX(string audioName)
    {
        PlaySFXInternal(audioName, null);
    }

    // Soittaa ääniefektin annetusta sijainnista pelimaailmassa
    // (esim. linnun tai vihollisen sijainnista), jotta 3D-ääni
    // kuulostaa tulevan oikeasta suunnasta.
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


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    public void PlayAmbient(string audioName)
    {
        // Jos tämä ambient-ääni soi jo, ei käynnistetä sitä uudelleen.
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

    // Pysäyttää nimetyn ambient-äänen, esim. kun pelaaja poistuu alueelta.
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


    // ---------------------------------------------------------
    // HELPERS - yhteiset apumetodit joita SFX, Music, Ambient ja UI
    // kaikki käyttävät äänen etsimiseen ja tarkistamiseen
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
    // DEVELOPMENT TEST (poistetaan myöhemmin kun oikeat eventit
    // alkavat käynnistää ääniä)
    // ---------------------------------------------------------

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
        {
            PlaySFX("BirdFlock");
        }
    }
}