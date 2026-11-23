using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Itsenäinen latausruutu. Lisää tämä tyhjään GameObjectiin siihen sceneen,
// jossa latausruutu halutaan näyttää.
//
// Skripti tekee mustan taustan itse. Teksti ja muu ulkoasu tehdään Unityssä:
// tee oma Canvas, laita sen sisään TextMeshPro-teksti (ja mitä muuta haluat),
// ja vedä se Canvas "Loading Content" -kenttään.
//
// Äänet hiljennetään AudioMixerin kautta: skripti laskee valittujen
// ryhmien (Exposed Parameters) äänenvoimakkuuden pois latauksen ajaksi
// ja nostaa ne takaisin alkuperäiseen arvoon häivytyksen mukana.
[DefaultExecutionOrder(-1000)] // ajetaan ennen muita skriptejä
public class LoadingScreen : MonoBehaviour
{
    // Muut skriptit voivat tarkistaa tämän: if (LoadingScreen.IsLoading) return;
    public static bool IsLoading { get; private set; }

    [Header("Ajat (sekunteina)")]
    [Tooltip("Ruutu on päällä vähintään tämän ajan.")]
    [SerializeField] float minTime = 1f;
    [Tooltip("Ruutu sulkeutuu viimeistään tämän ajan jälkeen.")]
    [SerializeField] float maxTime = 8f;
    [Tooltip("Päällä: ruutu sulkeutuu heti kun peli pyörii tasaisesti (mutta aikaisintaan minTime). Pois: ruutu on aina päällä maxTime-ajan.")]
    [SerializeField] bool closeWhenLoaded = true;
    [Tooltip("Kuinka kauan häivytys kestää.")]
    [SerializeField] float fadeDuration = 1f;

    [Header("Ääni (AudioMixer)")]
    [Tooltip("Pelin AudioMixer.")]
    [SerializeField] AudioMixer mixer;
    [Tooltip("Exposed Parameterit, jotka hiljennetään AINA latauksen ajaksi (esim. efektit, ambient, UI).")]
    [SerializeField] string[] mutedParameters = { "SFXVolume", "AmbientVolume", "UIVolume" };
    [Tooltip("Musiikkiryhmän Exposed Parameter.")]
    [SerializeField] string musicParameter = "MusicVolume";
    [Tooltip("Päällä: musiikki soi latauksen aikana. Pois: myös musiikki on hiljaa ja nousee häivytyksen mukana.")]
    [SerializeField] bool musicDuringLoading = true;

    [Header("Ulkoasu")]
    [Tooltip("Taustan väri.")]
    [SerializeField] Color backgroundColor = Color.black;
    [Tooltip("Graafikoiden tekemä Canvas (esim. TextMeshPro-teksti 'Loading...'). Näytetään taustan päällä ja häivytetään sen mukana. Voi olla scenessä oleva objekti tai prefab. Jos tyhjä, näytetään vain tausta.")]
    [SerializeField] GameObject loadingContent;

    [Header("Pelaaja")]
    [Tooltip("Vedä tähän pelaajan liikkumis-/ohjausskriptit (ja pause menu -skripti). Ne ovat pois päältä latauksen ajan.")]
    [SerializeField] Behaviour[] disableWhileLoading;

    [Header("Latauksen tunnistus (lisäasetukset)")]
    [Tooltip("Montako tasaista framea peräkkäin tarvitaan, jotta peli katsotaan ladatuksi.")]
    [SerializeField] int stableFramesNeeded = 30;
    [Tooltip("Frame on 'tasainen', jos se kestää alle tämän (0.05 s = 20 fps).")]
    [SerializeField] float maxFrameTime = 0.05f;

    const float SilentDb = -80f;

    GameObject backgroundObject;
    CanvasGroup backgroundGroup;

    GameObject contentObject;
    CanvasGroup contentGroup;
    Canvas contentCanvas;
    int contentOriginalOrder;

    // Hiljennettävät mixer-parametrit ja niiden alkuperäiset arvot
    string[] paramNames = new string[0];
    float[] originalDb = new float[0];
    bool audioMuted;
    bool holdMute; // true niin kauan kuin ruutu on täysin päällä

    void Awake()
    {
        IsLoading = true;
        BuildBackground();
        SetupContent();

        foreach (var b in disableWhileLoading)
            if (b != null) b.enabled = false;

        CollectParameters();
        MuteAudio();
    }

    void Start()
    {
        // Unity ei aina hyväksy mixerin muutoksia Awakessa, ja jokin muu skripti
        // (esim. AudioManager) on voinut asettaa äänenvoimakkuudet uudelleen.
        // Siksi hiljennetään vielä kerran tässä.
        MuteAudio();
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        float elapsed = 0f;
        int stableFrames = 0;

        // 1) Odotetaan
        holdMute = true;
        while (true)
        {
            yield return null;

            // Pidetään äänet hiljaa koko latauksen ajan, vaikka jokin muu skripti
            // (esim. AudioManagerin musiikin aloitus) yrittäisi nostaa niitä.
            MuteAudio();

            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            stableFrames = dt < maxFrameTime ? stableFrames + 1 : 0;

            if (elapsed >= maxTime) break;
            if (closeWhenLoaded && elapsed >= minTime && stableFrames >= stableFramesNeeded) break;
        }

        // 2) Häivytetään kuva ja nostetaan äänet
        holdMute = false;
        float duration = Mathf.Max(0.01f, fadeDuration);
        float f = 0f;
        while (f < duration)
        {
            f += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(f / duration);
            SetAlpha(1f - k);
            SetAudioLevel(k);
            yield return null;
        }

        // 3) Peli alkaa
        RestoreAudio();
        foreach (var b in disableWhileLoading)
            if (b != null) b.enabled = true;

        Cleanup();
        IsLoading = false;
        Destroy(this);
    }

    // LateUpdate ajetaan joka framessa vasta kaikkien muiden skriptien Updaten
    // ja coroutinejen jälkeen, joten tässä tehty hiljennys jää aina voimaan,
    // vaikka esim. AudioManager säätäisi musiikin voimakkuutta samassa framessa.
    void LateUpdate()
    {
        if (holdMute) MuteAudio();
    }

    void OnDestroy()
    {
        // Varmistus, jos scene vaihtuu kesken latauksen
        if (IsLoading)
        {
            IsLoading = false;
            RestoreAudio();
        }
    }

    // ---------- Ääni ----------

    void CollectParameters()
    {
        if (mixer == null)
        {
            Debug.LogWarning("LoadingScreen: Mixer-kenttä on tyhjä, joten ääniä ei hiljennetä.", this);
            return;
        }

        var names = new System.Collections.Generic.List<string>();
        if (mutedParameters != null)
            foreach (var p in mutedParameters)
                if (!string.IsNullOrEmpty(p)) names.Add(p);
        if (!musicDuringLoading && !string.IsNullOrEmpty(musicParameter))
            names.Add(musicParameter);

        var validNames = new System.Collections.Generic.List<string>();
        var values = new System.Collections.Generic.List<float>();
        foreach (var n in names)
        {
            if (mixer.GetFloat(n, out float db))
            {
                validNames.Add(n);
                values.Add(db);
            }
            else
            {
                Debug.LogWarning($"LoadingScreen: AudioMixerista ei löydy Exposed Parameteria nimeltä \"{n}\". Tarkista nimi (isot ja pienet kirjaimet).", this);
            }
        }

        paramNames = validNames.ToArray();
        originalDb = values.ToArray();
    }

    void MuteAudio()
    {
        if (mixer == null) return;
        for (int i = 0; i < paramNames.Length; i++)
        {
            // Jos joku muu skripti on ehtinyt muuttaa arvoa, otetaan se alkuperäiseksi
            if (mixer.GetFloat(paramNames[i], out float current) && current > SilentDb + 0.01f)
                originalDb[i] = current;
            mixer.SetFloat(paramNames[i], SilentDb);
        }
        audioMuted = true;
    }

    // k = 0 -> hiljaa, k = 1 -> alkuperäinen voimakkuus
    void SetAudioLevel(float k)
    {
        if (mixer == null || !audioMuted) return;
        for (int i = 0; i < paramNames.Length; i++)
        {
            float linear = Mathf.Pow(10f, originalDb[i] / 20f) * k;
            float db = linear > 0.0001f ? 20f * Mathf.Log10(linear) : SilentDb;
            mixer.SetFloat(paramNames[i], db);
        }
    }

    void RestoreAudio()
    {
        if (mixer == null || !audioMuted) return;
        for (int i = 0; i < paramNames.Length; i++)
            mixer.SetFloat(paramNames[i], originalDb[i]);
        audioMuted = false;
    }

    // ---------- Kuva ----------

    void SetAlpha(float a)
    {
        backgroundGroup.alpha = a;
        if (contentGroup != null) contentGroup.alpha = a;
    }

    void Cleanup()
    {
        Destroy(backgroundObject);
        if (contentObject != null)
        {
            if (contentCanvas != null) contentCanvas.sortingOrder = contentOriginalOrder;
            contentObject.SetActive(false);
        }
    }

    void BuildBackground()
    {
        backgroundObject = new GameObject("LoadingScreenBackground");
        backgroundObject.transform.SetParent(transform, false);

        var canvas = backgroundObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        backgroundObject.AddComponent<GraphicRaycaster>(); // estää klikkaukset alla olevaan UI:hin

        backgroundGroup = backgroundObject.AddComponent<CanvasGroup>();
        backgroundGroup.alpha = 1f;
        backgroundGroup.blocksRaycasts = true;

        var bg = new GameObject("Background").AddComponent<Image>();
        bg.transform.SetParent(backgroundObject.transform, false);
        bg.color = backgroundColor;
        var rt = bg.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void SetupContent()
    {
        if (loadingContent == null) return;

        // Prefab luodaan sceneen, scenessä oleva objekti otetaan käyttöön sellaisenaan
        contentObject = loadingContent.scene.IsValid()
            ? loadingContent
            : Instantiate(loadingContent);
        contentObject.SetActive(true);

        // Nostetaan graafikoiden Canvas taustan päälle (palautetaan lopuksi)
        var parentCanvas = contentObject.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null)
        {
            contentCanvas = parentCanvas.rootCanvas;
            contentOriginalOrder = contentCanvas.sortingOrder;
            contentCanvas.sortingOrder = 32001;
        }
        else
        {
            Debug.LogWarning("LoadingScreen: Loading Content ei ole Canvasin sisällä, joten se ei näy. Vedä kenttään Canvas.", this);
        }

        contentGroup = contentObject.GetComponent<CanvasGroup>();
        if (contentGroup == null) contentGroup = contentObject.AddComponent<CanvasGroup>();
        contentGroup.alpha = 1f;
    }
}