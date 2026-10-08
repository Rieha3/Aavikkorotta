using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Liitetään "PauseManager"-GameObjectiin. PauseManagerin pitää olla koko ajan aktiivinen,
// vain PausePanel on aluksi pois päältä.
public class PauseMenu : MonoBehaviour
{
    // Muut scriptit (esim. pelaajan input) voivat tarkistaa: if (PauseMenu.IsPaused) return;
    public static bool IsPaused { get; private set; }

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

    [Header("Musiikki")]
    [Tooltip("Musiikin AudioSource. Jos tyhjä, musiikkiin ei kosketa.")]
    [SerializeField] private AudioSource musicSource;
    [Tooltip("Päällä: musiikki pysähtyy pausen ajaksi. Pois: musiikki jatkuu vaimennettuna.")]
    [SerializeField] private bool pauseMusic = false;
    [Tooltip("Vaimennetun musiikin voimakkuus suhteessa normaaliin (0.2 = 20 %)")]
    [Range(0f, 1f)]
    [SerializeField] private float mutedVolumeMultiplier = 0.2f;
    [Tooltip("Kuinka nopeasti vaimennus tapahtuu")]
    [SerializeField] private float musicFadeSpeed = 2f;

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

    private float baseMusicVolume;
    private float targetMusicVolume;
    private bool musicFading;
    private bool previousIgnoreListenerPause;

    void Awake()
    {
        IsPaused = false;
        pauseMenuUI.SetActive(false);
    }

    void OnDestroy()
    {
        // Varmistus: ei jätetä peliä jäätyneeksi jos scene vaihtuu pausen aikana
        if (IsPaused) ResetPauseState();
    }

    void Update()
    {
        HandlePauseInput();

        UpdateMusicFade();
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

        // Musiikki
        if (musicSource != null && !pauseMusic)
        {
            // Musiikki ohittaa AudioListener.pause:n ja jatkaa vaimennettuna
            previousIgnoreListenerPause = musicSource.ignoreListenerPause;
            musicSource.ignoreListenerPause = true;

            baseMusicVolume = musicSource.volume;
            targetMusicVolume = baseMusicVolume * mutedVolumeMultiplier;
            musicFading = true;
        }

        // Valitaan ensimmäinen nappi. Valinnan säilymisestä huolehtii MenuSelectionKeeper PausePanelissa.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelected);
        }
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

        if (musicSource != null && !pauseMusic)
        {
            musicSource.ignoreListenerPause = previousIgnoreListenerPause;
            targetMusicVolume = baseMusicVolume;
            musicFading = true; // musiikki nousee takaisin normaaliin
        }
    }

    // ---------- NAPIT ----------

    // Liitä Save game -napin OnClick()-tapahtumaan
    public void SaveGame()
    {
        Debug.Log("Save game: tallennusjärjestelmää ei ole vielä kytketty.");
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

    // ---------- MUSIIKKI ----------

    private void UpdateMusicFade()
    {
        if (!musicFading || musicSource == null) return;

        // unscaledDeltaTime, koska Time.timeScale on 0 pausen aikana
        musicSource.volume = Mathf.MoveTowards(
            musicSource.volume,
            targetMusicVolume,
            musicFadeSpeed * Time.unscaledDeltaTime);

        if (Mathf.Approximately(musicSource.volume, targetMusicVolume))
            musicFading = false;
    }
}