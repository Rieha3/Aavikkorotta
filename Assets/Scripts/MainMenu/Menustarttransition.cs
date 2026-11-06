using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Start Game -siirtymä: taustakuva (ja halutessa valikko) haihtuu, alta paljastuu video,
/// video loppuu (tai aikaraja täyttyy), ruutu häipyy mustaksi ja peli käynnistyy.
///
/// KÄYTTÖ
/// 1. Liitä tämä skripti mihin tahansa pysyvään objektiin (esim. tyhjä objekti "StartTransition").
/// 2. Vedä Background Canvas (alempi canvas, jossa taistan kuva) ja Menu Canvas -kenttiin.
/// 3. Vedä video (mp4) Video Clip -kenttään.
/// 4. Aseta Start Game -napin On Click -listaan: MenuStartTransition.Begin
///    (ei enää suoraan vanhaa aloitusfunktiota).
/// 5. Vanha aloitusfunktio (esim. MainMenuController.StartGame) laitetaan tämän skriptin
///    On Finished -listaan, tai kirjoitetaan Scene To Load -kenttään scenen nimi.
///
/// Video- ja häivytyskerrokset luodaan automaattisesti ajon aikana, eikä niitä tarvitse tehdä käsin.
/// Kaikki ajat lasketaan Time.unscaledDeltaTimella, joten siirtymä toimii myös Time.timeScale = 0 aikana.
/// </summary>
public class MenuStartTransition : MonoBehaviour
{
    public enum VideoFit
    {
        FitInside,    // koko video näkyy, reunoille jää tarvittaessa Letterbox Color -palkit
        FillAndCrop,  // video täyttää koko ruudun, reunoilta leikkautuu pois osa
        Stretch       // venytetään koko ruudulle (vääristää kuvan, jos kuvasuhde on eri)
    }

    public enum MusicFadeMode
    {
        None,       // ei kosketa musiikkiin
        AtStart,    // musiikki häivytetään heti, kun Start painetaan
        AtEnd       // musiikki häivytetään lopun mustaksi häivytyksen aikana
    }

    [Header("Canvaset")]
    [Tooltip("Alempi canvas, jossa taistan kuva on. Tämä haihtuu ensin.")]
    [SerializeField] private Canvas backgroundCanvas;

    [Tooltip("Ylempi canvas, jossa napit ja otsikko ovat.")]
    [SerializeField] private Canvas menuCanvas;

    [Tooltip("Päällä: valikko (napit ym.) haihtuu myös pois Start-painalluksesta. " +
             "Pois: valikko jää näkyviin videon päälle, mutta nappeja ei voi enää painaa.")]
    [SerializeField] private bool hideMenuCanvas = true;

    [Header("Ensimmäinen haihtuminen")]
    [Tooltip("Kuinka kauan taustakuvan haihtuminen kestää sekunteina (esim. 0.5 tai 0.67).")]
    [Min(0f)][SerializeField] private float backgroundFadeTime = 0.5f;

    [Tooltip("Kuinka kauan valikon haihtuminen kestää sekunteina (käytössä vain, jos Hide Menu Canvas on päällä).")]
    [Min(0f)][SerializeField] private float menuFadeTime = 0.3f;

    [Header("Video")]
    [Tooltip("Siirtymävideo (mp4 tms., tuotu Unityyn). Tyhjä = ei videota, vain häivytys suoraan lopetukseen.")]
    [SerializeField] private VideoClip videoClip;

    [Tooltip("Miten video sovitetaan ruutuun, jos sen kuvasuhde tai koko ei vastaa ruutua.")]
    [SerializeField] private VideoFit videoFit = VideoFit.FitInside;

    [Tooltip("Valinnainen: UI-objekti (RectTransform), joka määrää, missä kohdassa ruutua video näytetään. " +
             "Tyhjä = video käyttää koko ruudun. Tee tyhjä Image/Panel Menu Canvasiin, aseta se haluamaasi kohtaan ja vedä tähän. " +
             "Panelin ei tarvitse olla näkyvä (voit laittaa sen pois päältä).")]
    [SerializeField] private RectTransform videoArea;

    [Tooltip("Käytössä vain, kun Video Area on asetettu. Päällä: videon takana on Letterbox Color koko ruudun peittävänä. " +
             "Pois: väri vain video-alueen kohdalla, muu ruutu jää läpinäkyväksi (näkyy se, mikä on canvasien takana).")]
    [SerializeField] private bool letterboxCoversWholeScreen = true;

    [Tooltip("Väri, joka näkyy videon takana ja reunapalkkeina (FitInside). Yleensä musta.")]
    [SerializeField] private Color letterboxColor = Color.black;

    [Tooltip("Päällä: video alkaa pyöriä jo taustakuvan haihtuessa. " +
             "Pois: video alkaa vasta, kun taustakuva on kokonaan haihtunut.")]
    [SerializeField] private bool startVideoDuringFade = false;

    [Tooltip("Videon enimmäiskesto sekunteina. 0 = soitetaan videon loppuun asti. " +
             "Jos arvo on pienempi kuin videon pituus, video katkaistaan tähän (häivytys alkaa tästä).")]
    [Min(0f)][SerializeField] private float maxVideoSeconds = 0f;

    [Header("Videon ääni")]
    [Tooltip("Päällä: videon oma ääniraita soitetaan.")]
    [SerializeField] private bool playVideoAudio = true;

    [Range(0f, 1f)][SerializeField] private float videoVolume = 1f;

    [Tooltip("Valinnainen: Mixer-ryhmä (esim. SFX), jolloin videon äänenvoimakkuus noudattaa pelin asetuksia.")]
    [SerializeField] private AudioMixerGroup videoMixerGroup;

    [Header("Toinen haihtuminen (lopetus)")]
    [Tooltip("Kuinka kauan häivytys mustaksi kestää sekunteina.")]
    [Min(0f)][SerializeField] private float endFadeTime = 0.6f;

    [Tooltip("Häivytyksen väri. Yleensä musta.")]
    [SerializeField] private Color endFadeColor = Color.black;

    [Tooltip("Päällä: häivytys alkaa jo ennen videon loppua, niin että se on valmis juuri videon päättyessä. " +
             "Pois: häivytys alkaa vasta, kun video on loppunut (viimeinen ruutu jää hetkeksi näkyviin).")]
    [SerializeField] private bool endFadeOverlapsVideo = false;

    [Tooltip("Milloin valikon musiikki häivytetään (käyttää AudioManageria).")]
    [SerializeField] private MusicFadeMode musicFade = MusicFadeMode.AtEnd;

    [Header("Lopuksi")]
#if UNITY_EDITOR
    [Tooltip("Vedä tähän scene Project-ikkunasta. Nimi kopioituu automaattisesti alla olevaan kenttään. " +
             "Scenen pitää olla lisättynä File > Build Profiles (Build Settings) -listaan.")]
    [SerializeField] private UnityEditor.SceneAsset sceneAsset;
#endif

    [Tooltip("Ladattavan scenen nimi (täyttyy itsestään, kun vedät scenen yllä olevaan kenttään). " +
             "Jätä tyhjäksi, jos käytät On Finished -tapahtumaa (esim. vanha StartGame-funktio). Älä käytä molempia.")]
    [SerializeField] private string sceneToLoad = "";

    [Tooltip("Suoritetaan, kun toinen haihtuminen on valmis (ruutu on musta). Vedä tähän vanha aloitusfunktio.")]
    public UnityEvent onFinished;

    [Header("Testaus")]
    [Tooltip("Päällä: siirtymän jälkeen kaikki palautetaan ennalleen noin sekunnin kuluttua, " +
             "jotta voit kokeilla uudestaan ilman scenen lataamista. Pidä POIS oikeassa pelissä.")]
    [SerializeField] private bool restoreAfterFinish = false;

    [SerializeField] private bool debugLog = false;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (sceneAsset != null)
            sceneToLoad = sceneAsset.name;
    }
#endif

    // ---------- tila ----------

    private CanvasGroup bgGroup;
    private CanvasGroup menuGroup;

    private GameObject videoLayer;
    private RenderTexture videoTexture;
    private VideoPlayer vp;
    private AudioSource videoAudio;

    private GameObject fadeLayer;
    private CanvasGroup fadeGroup;

    private bool running;
    private bool skipRequested;
    private bool videoEnded;

    // ---------- JULKISET ----------

    /// <summary>Käynnistää siirtymän. Liitä Start Game -napin On Click -listaan.</summary>
    public void Begin()
    {
        if (running) return;

        if (backgroundCanvas == null)
        {
            Debug.LogError("MenuStartTransition: Background Canvas puuttuu.", this);
            return;
        }

        StartCoroutine(Run());
    }

    /// <summary>Ohittaa videon ja siirtyy suoraan lopetushäivytykseen (esim. näppäimelle tai napille).</summary>
    public void Skip()
    {
        skipRequested = true;
    }

    /// <summary>Palauttaa valikon ja poistaa väliaikaiset kerrokset (testaukseen).</summary>
    public void ResetTransition()
    {
        StopAllCoroutines();
        CleanupLayers();

        if (bgGroup != null) bgGroup.alpha = 1f;
        if (menuGroup != null)
        {
            menuGroup.alpha = 1f;
            menuGroup.interactable = true;
            menuGroup.blocksRaycasts = true;
        }

        running = false;
        skipRequested = false;
        videoEnded = false;
    }

    // ---------- SIIRTYMÄ ----------

    private IEnumerator Run()
    {
        running = true;
        skipRequested = false;
        videoEnded = false;

        bgGroup = GetGroup(backgroundCanvas);
        menuGroup = menuCanvas != null ? GetGroup(menuCanvas) : null;

        // Estetään uudet painallukset heti
        if (menuGroup != null)
        {
            menuGroup.interactable = false;
            menuGroup.blocksRaycasts = false;
        }

        bgGroup.interactable = false;
        bgGroup.blocksRaycasts = false;

        bool hasVideo = videoClip != null;

        if (hasVideo) BuildVideoLayer();
        BuildFadeLayer();

        if (musicFade == MusicFadeMode.AtStart) FadeMusic(Mathf.Max(0.05f, backgroundFadeTime));

        // --- 1. Taustakuva (ja valikko) haihtuu ---
        bool videoStarted = false;
        float bgT = Mathf.Max(0.0001f, backgroundFadeTime);
        float menuT = Mathf.Max(0.0001f, menuFadeTime);
        float total = Mathf.Max(backgroundFadeTime, (hideMenuCanvas && menuGroup != null) ? menuFadeTime : 0f);

        for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
        {
            bgGroup.alpha = 1f - Mathf.Clamp01(t / bgT);

            if (hideMenuCanvas && menuGroup != null)
                menuGroup.alpha = 1f - Mathf.Clamp01(t / menuT);

            if (hasVideo && startVideoDuringFade && !videoStarted && vp.isPrepared)
            {
                PlayVideo();
                videoStarted = true;
            }

            yield return null;
        }

        bgGroup.alpha = 0f;
        if (hideMenuCanvas && menuGroup != null) menuGroup.alpha = 0f;

        // --- 2. Video ---
        if (hasVideo)
        {
            // Odotetaan, että video on valmisteltu (yleensä jo valmis)
            float waited = 0f;
            while (!vp.isPrepared && waited < 8f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!vp.isPrepared)
            {
                Debug.LogWarning("MenuStartTransition: videon valmistelu ei onnistunut, ohitetaan video.", this);
                hasVideo = false;
            }
            else
            {
                if (!videoStarted) PlayVideo();

                float videoLen = (float)vp.length;
                float playLen = maxVideoSeconds > 0f ? Mathf.Min(videoLen, maxVideoSeconds) : videoLen;
                float endAt = Mathf.Max(0f, playLen - (endFadeOverlapsVideo ? endFadeTime : 0f));

                if (debugLog)
                    Debug.Log($"MenuStartTransition: video {videoLen:0.00}s, häivytys alkaa {endAt:0.00}s kohdalla.", this);

                float playStart = Time.unscaledTime;

                while (!skipRequested)
                {
                    float elapsed = Time.unscaledTime - playStart;

                    if (elapsed >= endAt) break;
                    if (videoEnded) break;
                    if (elapsed > videoLen + 2f) break; // varmistus, jos loppu-tapahtuma jäi tulematta

                    yield return null;
                }
            }
        }

        // --- 3. Lopetushäivytys ---
        if (musicFade == MusicFadeMode.AtEnd) FadeMusic(Mathf.Max(0.05f, endFadeTime));

        float endT = Mathf.Max(0.0001f, endFadeTime);

        for (float t = 0f; t < endFadeTime; t += Time.unscaledDeltaTime)
        {
            fadeGroup.alpha = Mathf.Clamp01(t / endT);
            yield return null;
        }

        fadeGroup.alpha = 1f;

        if (vp != null) vp.Stop();
        if (videoAudio != null) videoAudio.Stop();

        yield return null; // yksi ruutu mustaa ennen latausta

        // --- 4. Peli käynnistyy ---
        if (debugLog) Debug.Log("MenuStartTransition: valmis.", this);

        onFinished?.Invoke();

        if (!string.IsNullOrEmpty(sceneToLoad))
            SceneManager.LoadScene(sceneToLoad);

        if (restoreAfterFinish)
        {
            yield return new WaitForSecondsRealtime(1f);
            ResetTransition();
        }
    }

    // ---------- VIDEO ----------

    private void PlayVideo()
    {
        if (vp == null) return;
        vp.Play();
        if (videoAudio != null && playVideoAudio) videoAudio.Play();
    }

    private void OnVideoEnd(VideoPlayer source)
    {
        videoEnded = true;
    }

    // Luo videokerroksen: oma Canvas taustakuva-canvasin alapuolelle
    private void BuildVideoLayer()
    {
        videoLayer = new GameObject("StartTransition_VideoLayer", typeof(RectTransform));
        Canvas canvas = videoLayer.AddComponent<Canvas>();
        CopyCanvasSettings(backgroundCanvas, canvas, -1);

        // Video-alue: koko ruutu tai valittu RectTransform
        RectTransform area = CreateArea(videoLayer.transform, "VideoArea");
        bool custom = videoArea != null;
        if (custom) ApplyScreenRect(area, videoArea);

        // Tausta / reunapalkit
        Transform letterParent = (custom && letterboxCoversWholeScreen) ? videoLayer.transform : area;
        GameObject bgGo = new GameObject("Letterbox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(letterParent, false);
        bgGo.transform.SetAsFirstSibling();
        Stretch(bgGo.GetComponent<RectTransform>());
        Image bgImg = bgGo.GetComponent<Image>();
        bgImg.color = letterboxColor;
        bgImg.raycastTarget = false;

        // Itse video
        GameObject rawGo = new GameObject("Video", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        rawGo.transform.SetParent(area, false);
        RectTransform rawRt = rawGo.GetComponent<RectTransform>();
        RawImage raw = rawGo.GetComponent<RawImage>();
        raw.raycastTarget = false;

        int w = Mathf.Max(2, (int)videoClip.width);
        int h = Mathf.Max(2, (int)videoClip.height);

        videoTexture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
        videoTexture.Create();
        raw.texture = videoTexture;

        if (videoFit == VideoFit.Stretch)
        {
            Stretch(rawRt);
        }
        else
        {
            AspectRatioFitter fitter = rawGo.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)w / h;
            fitter.aspectMode = videoFit == VideoFit.FitInside
                ? AspectRatioFitter.AspectMode.FitInParent
                : AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        // FillAndCrop: rajataan ylimenevä osa pois video-alueen reunoilla
        if (videoFit == VideoFit.FillAndCrop)
            area.gameObject.AddComponent<RectMask2D>();

        // VideoPlayer
        vp = videoLayer.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.isLooping = false;
        vp.skipOnDrop = true;
        vp.source = VideoSource.VideoClip;
        vp.clip = videoClip;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = videoTexture;
        vp.loopPointReached += OnVideoEnd;

        if (playVideoAudio && videoClip.audioTrackCount > 0)
        {
            videoAudio = videoLayer.AddComponent<AudioSource>();
            videoAudio.playOnAwake = false;
            videoAudio.spatialBlend = 0f;
            videoAudio.volume = videoVolume;
            videoAudio.outputAudioMixerGroup = videoMixerGroup;

            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.EnableAudioTrack(0, true);
            vp.SetTargetAudioSource(0, videoAudio);
        }
        else
        {
            vp.audioOutputMode = VideoAudioOutputMode.None;
        }

        vp.Prepare();
    }

    // Luo päällimmäisen häivytyskerroksen (alussa läpinäkyvä)
    private void BuildFadeLayer()
    {
        fadeLayer = new GameObject("StartTransition_FadeLayer", typeof(RectTransform));
        Canvas canvas = fadeLayer.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        fadeGroup = fadeLayer.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.interactable = false;
        fadeGroup.blocksRaycasts = false;

        GameObject imgGo = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imgGo.transform.SetParent(fadeLayer.transform, false);
        Stretch(imgGo.GetComponent<RectTransform>());

        Image img = imgGo.GetComponent<Image>();
        img.color = endFadeColor;
        img.raycastTarget = false;
    }

    private void CleanupLayers()
    {
        if (vp != null)
        {
            vp.loopPointReached -= OnVideoEnd;
            vp.Stop();
        }

        if (videoLayer != null) Destroy(videoLayer);
        if (fadeLayer != null) Destroy(fadeLayer);

        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }

        videoLayer = null;
        fadeLayer = null;
        videoTexture = null;
        vp = null;
        videoAudio = null;
        fadeGroup = null;
    }

    private void OnDestroy()
    {
        CleanupLayers();
    }

    // ---------- APUFUNKTIOT ----------

    // Kopioi taustakuva-canvasin tila, jotta video asettuu oikeaan kohtaan järjestyksessä
    private static void CopyCanvasSettings(Canvas source, Canvas target, int orderOffset)
    {
        Canvas root = source.rootCanvas != null ? source.rootCanvas : source;

        target.renderMode = root.renderMode;
        target.worldCamera = root.worldCamera;
        target.planeDistance = root.planeDistance;
        target.sortingLayerID = root.sortingLayerID;
        target.sortingOrder = root.sortingOrder + orderOffset;
    }

    private static RectTransform CreateArea(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        Stretch(rt);
        return rt;
    }

    // Asettaa rt:n peittämään saman kohdan ruudusta kuin source, riippumatta canvasin tyypistä.
    private void ApplyScreenRect(RectTransform rt, RectTransform source)
    {
        Canvas c = source.GetComponentInParent<Canvas>();
        Camera cam = (c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? c.rootCanvas.worldCamera : null;

        Vector3[] corners = new Vector3[4];
        source.GetWorldCorners(corners);

        Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);

        rt.anchorMin = new Vector2(Mathf.Clamp01(bl.x / Screen.width), Mathf.Clamp01(bl.y / Screen.height));
        rt.anchorMax = new Vector2(Mathf.Clamp01(tr.x / Screen.width), Mathf.Clamp01(tr.y / Screen.height));
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static CanvasGroup GetGroup(Canvas canvas)
    {
        CanvasGroup g = canvas.GetComponent<CanvasGroup>();
        if (g == null) g = canvas.gameObject.AddComponent<CanvasGroup>();
        return g;
    }

    private static void FadeMusic(float duration)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.FadeOutMusic(duration);
    }
}