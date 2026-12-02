using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// =====================================================================
// MUUTOKSET (5.11.2026)
//
// 1. gamePausedEvent tarkistetaan ennen käyttöä (Pause ja Resume).
//    Jos kenttä on tyhjä Inspectorissa, peli ei enää kaadu virheeseen
//    kesken pausen. Consoleen tulee varoitus, jotta puute huomataan.
//
// HUOM: myös GameSettingsController reagoi Esc-näppäimeen. Jos molemmat
// ovat samassa scenessä, laita toisesta Esc pois päältä (tässä Use Escape Key).
//
// Kaikki muutoskohdat on merkitty koodiin kommentilla "MUUTOS".
// =====================================================================

// Liitetään "PauseManager"-GameObjectiin. PauseManagerin pitää olla koko ajan aktiivinen,
// vain PausePanel on aluksi pois päältä.
public class PauseMenu : MonoBehaviour
{
    // Muut scriptit (esim. pelaajan input) voivat tarkistaa: if (PauseMenu.IsPaused) return;
    [field: SerializeField] public static bool IsPaused { get; private set; }
    [field: SerializeField] public bool isPaused => IsPaused;

    [Header("UI")]
    [Tooltip("PausePanel-objekti (Canvasin alla)")]
    [SerializeField] private GameObject pauseMenuUI;
    [Tooltip("Nappi joka valitaan kun valikko aukeaa (Continue)")]
    [SerializeField] private GameObject firstSelected;

    [Header("Input")]
    [SerializeField] private bool useEscapeKey = true;
    [Tooltip("Väliaikainen testinäppäin, voi ottaa pois myöhemmin")]
    [SerializeField] private bool useTestPKey = true;

    [Header("Scene")]
    [Tooltip("Main menu -scenen nimi (pitää olla Build Settingsissä)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Musiikki ja ambient")]
    [Tooltip("Päällä: musiikki ja ambient pysähtyvät pausen ajaksi muiden äänien mukana. " +
             "Pois: ne jatkavat soimista vaimennettuna. UI-äänet soivat aina.")]
    [SerializeField] private bool pauseMusic = false;
    [Tooltip("AudioManagerin ambient-poolin AudioSource-objektien nimen alku (AudioManager nimeää ne Ambient_...).")]
    [SerializeField] private string ambientSourcePrefix = "Ambient_";

    [Header("Vaimennus (AudioManagerin mainAudioMixer)")]
    [Tooltip("Mixerin exposed-parametrit, jotka ohjaavat Lowpass Simple -efektin Cutoff freq -arvoa. " +
             "Käytä eri nimiä kuin volume-parametreissa (musicVolume, ambientVolume jne.).")]
    [SerializeField] private string[] lowpassParameters = { "musicPauseCutoff", "ambientPauseCutoff" };
    [Tooltip("Cutoff normaalitilassa (Hz). 22000 = ei vaikutusta.")]
    [SerializeField] private float normalCutoff = 22000f;
    [Tooltip("Cutoff pausen aikana (Hz). Pienempi = tukkoisempi ääni.")]
    [SerializeField] private float pausedCutoff = 700f;
    [Tooltip("Siirtymän kesto sekunteina")]
    [SerializeField] private float transitionTime = 0.4f;

    [Header("Tallennus")]
    [Tooltip("Kytke tähän myöhemmin oikea tallennusfunktio")]
    public UnityEvent onSaveGame;

    [Header("Pelaajan input pausen aikana")]
    [Tooltip("Komponentit jotka kytketään pois pausen ajaksi (esim. kameran kääntö). " +
             "Raahaa scenestä. Vain ne jotka olivat päällä, kytketään takaisin päälle.")]
    [SerializeField] private Behaviour[] disableWhilePaused;

    // Sisäinen tila
    private bool[] wasEnabled;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private readonly List<AudioSource> keptSources = new List<AudioSource>();
    private readonly List<bool> keptPreviousIgnore = new List<bool>();

    private float mixerBlend;   // 0 = normaali, 1 = täysin vaimennettu
    private float mixerTarget;

    // AudioManager on DontDestroyOnLoad-singleton, ja sillä on oma mixer
    private AudioMixer Mixer =>
        AudioManager.Instance != null ? AudioManager.Instance.mainAudioMixer : null;

    [Header("Broadcasting Events")]
    [Tooltip("Ilmoittaa muille järjestelmille, kun peli pysäytetään tai jatkuu. Pitää olla asetettuna.")]
    [SerializeField] private BoolEventChannelSO gamePausedEvent;


    void Awake()
    {
        IsPaused = false;
        pauseMenuUI.SetActive(false);
    }

    void Start()
    {
        // Varmistetaan puhdas lähtötila (mixerin arvot voivat jäädä edelliseltä kerralta).
        // Tehdään Startissa, jotta AudioManagerin Instance on varmasti jo asetettu.
        mixerBlend = 0f;
        mixerTarget = 0f;
        ApplyMixerBlend(0f);
    }

    void OnDestroy()
    {
        // Varmistus: ei jätetä peliä jäätyneeksi tai musiikkia tukkoiseksi scene-vaihdossa
        if (IsPaused) ResetPauseState();
        else ApplyMixerBlend(0f);
    }

    void Update()
    {
        HandlePauseInput();
        UpdateMixerFade();
    }

    // ---------- INPUT ----------

    private void HandlePauseInput()
    {
        bool togglePressed = false;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (useEscapeKey && kb.escapeKey.wasPressedThisFrame) togglePressed = true;
            if (useTestPKey && kb.pKey.wasPressedThisFrame) togglePressed = true;
        }

        var pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.startButton.wasPressedThisFrame) togglePressed = true;

            // B-nappi (PS: ympyrä) sulkee valikon
            if (IsPaused && pad.buttonEast.wasPressedThisFrame) togglePressed = true;
        }

        if (togglePressed)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    // ---------- PAUSE / RESUME ----------

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;

        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Hiiri näkyviin (jos peli lukitsee kursorin)
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Pelaajan input / kameran kääntö pois päältä
        DisablePlayerComponents();

        // UI-äänet (ja tarvittaessa musiikki + ambient) jatkavat AudioListener.pausen yli
        KeepSourcesPlaying();

        // Musiikki ja ambient vaimennetaan mixerin lowpass-suodattimella
        mixerTarget = pauseMusic ? 0f : 1f;

        // Valitaan ensimmäinen nappi. Valinnan säilymisestä huolehtii MenuSelectionKeeper PausePanelissa.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelected);
        }

        // MUUTOS: tarkistetaan, että event on asetettu, ennen kuin sitä kutsutaan.
        RaisePausedEvent(true);
    }

    // Liitä Continue-napin OnClick()-tapahtumaan
    public void Resume()
    {
        if (!IsPaused) return;

        pauseMenuUI.SetActive(false);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        RestorePlayerComponents();
        RestoreSources();

        mixerTarget = 0f; // vaimennus häviää pehmeästi

        // MUUTOS: tarkistetaan, että event on asetettu, ennen kuin sitä kutsutaan.
        RaisePausedEvent(false);
    }

    // MUUTOS: uusi apumetodi. Kutsuu gamePausedEventiä vain, jos se on asetettu
    // Inspectorissa. Muuten Consoleen tulee varoitus eikä peli kaadu.
    private void RaisePausedEvent(bool paused)
    {
        if (gamePausedEvent != null)
        {
            gamePausedEvent.RaiseEvent(paused);
        }
        else
        {
            //Debug.LogWarning("PauseMenu: Game Paused Event puuttuu Inspectorista. Muut järjestelmät eivät saa tietoa pausesta.", this);
        }
    }

    // ---------- NAPIT ----------

    // Liitä Save game -napin OnClick()-tapahtumaan
    public void SaveGame()
    {
        //Debug.Log("Save game: tallennusjärjestelmää ei ole vielä kytketty.");
        onSaveGame?.Invoke();
    }

    // Liitä Quit game -napin OnClick()-tapahtumaan
    public void QuitToMainMenu()
    {
        // Tärkeää: timeScale takaisin ykköseen ennen scenen vaihtoa,
        // muuten main menu jäisi jäätyneeksi.
        ResetPauseState();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void ResetPauseState()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        RestorePlayerComponents();
        RestoreSources();

        // Mixerin arvot säilyvät scenejen yli, joten palautetaan heti normaaliksi
        mixerBlend = 0f;
        mixerTarget = 0f;
        ApplyMixerBlend(0f);
    }

    // ---------- PELAAJAN INPUT ----------

    private void DisablePlayerComponents()
    {
        if (disableWhilePaused == null) return;

        wasEnabled = new bool[disableWhilePaused.Length];
        for (int i = 0; i < disableWhilePaused.Length; i++)
        {
            Behaviour b = disableWhilePaused[i];
            if (b == null) continue;

            wasEnabled[i] = b.enabled; // muistetaan oliko päällä
            b.enabled = false;
        }
    }

    private void RestorePlayerComponents()
    {
        if (disableWhilePaused == null || wasEnabled == null) return;

        for (int i = 0; i < disableWhilePaused.Length && i < wasEnabled.Length; i++)
        {
            Behaviour b = disableWhilePaused[i];
            if (b != null && wasEnabled[i]) b.enabled = true;
        }

        wasEnabled = null;
    }

    // ---------- ÄÄNILÄHTEET ----------

    // AudioListener.pause pysäyttää kaikki äänet, paitsi lähteet joilla ignoreListenerPause on päällä.
    // Lähteet haetaan suoraan AudioManagerilta, joten niitä ei tarvitse raahata käsin.
    private void KeepSourcesPlaying()
    {
        AudioManager am = AudioManager.Instance;
        if (am == null) return;

        // UI-äänet soivat aina (esim. pause menun nappiäänet)
        Keep(am.uiSource);

        if (pauseMusic) return;

        // Musiikki
        Keep(am.musicSource);

        // Ambient-poolin lähteet ovat AudioManagerin lapsiobjekteja (Ambient_Pooled_0 jne.)
        foreach (AudioSource s in am.GetComponentsInChildren<AudioSource>(true))
        {
            if (s != null && s.gameObject.name.StartsWith(ambientSourcePrefix))
                Keep(s);
        }
    }

    private void Keep(AudioSource s)
    {
        if (s == null || keptSources.Contains(s)) return;

        keptSources.Add(s);
        keptPreviousIgnore.Add(s.ignoreListenerPause);
        s.ignoreListenerPause = true;
    }

    private void RestoreSources()
    {
        for (int i = 0; i < keptSources.Count; i++)
        {
            if (keptSources[i] != null)
                keptSources[i].ignoreListenerPause = keptPreviousIgnore[i];
        }

        keptSources.Clear();
        keptPreviousIgnore.Clear();
    }

    // ---------- VAIMENNUS (AUDIO MIXER) ----------

    // unscaledDeltaTime, koska Time.timeScale on 0 pausen aikana
    private void UpdateMixerFade()
    {
        if (Mathf.Approximately(mixerBlend, mixerTarget)) return;

        mixerBlend = Mathf.MoveTowards(
            mixerBlend,
            mixerTarget,
            Time.unscaledDeltaTime / Mathf.Max(0.01f, transitionTime));

        ApplyMixerBlend(mixerBlend);
    }

    // Interpoloidaan cutoff logaritmisesti, jolloin siirtymä kuulostaa tasaiselta
    private void ApplyMixerBlend(float blend)
    {
        AudioMixer m = Mixer;
        if (m == null || lowpassParameters == null) return;

        float from = Mathf.Max(10f, normalCutoff);
        float to = Mathf.Max(10f, pausedCutoff);
        float cutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(from), Mathf.Log(to), blend));

        foreach (string parameter in lowpassParameters)
        {
            if (!string.IsNullOrEmpty(parameter))
                m.SetFloat(parameter, cutoff);
        }
    }
}