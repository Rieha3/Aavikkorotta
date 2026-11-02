using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameSceneName;


    // MainMenuScenessä oleva GameSettingsController-popup.
    // Tämä pidetään aluksi pois päältä ja aktivoidaan Settings-painikkeesta.
    [SerializeField] private GameObject gameSettingsPopup;

    // CanvasGroup of the Main Menu button panel.
    // Used to disable menu interaction/navigation while Settings is open,
    // without hiding the Main Menu visually.
    [SerializeField] private CanvasGroup mainMenuPanel;

    // Button that receives keyboard/gamepad focus
    // when returning from Settings to the Main Menu.
    [SerializeField] private GameObject firstMenuSelected;

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

   
    /// <summary>
    /// Opens the Game Settings popup from the Main Menu.
    ///
    /// The popup root is activated first. After that, the main SettingsPanel
    /// is explicitly shown again in case it was disabled when Settings
    /// was previously closed.
    /// </summary>
    public void OpenSettings()
    {
        // Keep the Main Menu visible, but prevent its buttons from
        // receiving mouse, keyboard or gamepad interaction while Settings is open.
        mainMenuPanel.interactable = false;
        mainMenuPanel.blocksRaycasts = false;

        gameSettingsPopup.SetActive(true);

        GameSettingsController settingsController =
            gameSettingsPopup.GetComponent<GameSettingsController>();

        settingsController.controlsPanel.SetActive(false);
        settingsController.settingsPanel.SetActive(true);

        // Give keyboard/gamepad focus to the default Settings button.
        settingsController.SelectFirstSettingsElement();
    }

    /// <summary>
    /// Restores interaction with the Main Menu after the Settings popup closes.
    /// The menu has remained visible, so only its interaction needs to be enabled again.
    /// </summary>
    public void ReturnToMainMenu()
    {
        mainMenuPanel.interactable = true;
        mainMenuPanel.blocksRaycasts = true;
    }

    public void ExitGame()
    {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            Application.Quit();
    #endif
    }

    /// <summary>
    /// Restores keyboard/gamepad focus to the Main Menu.
    /// </summary>
    public void SelectFirstMenuElement()
    {
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstMenuSelected);
    }
}