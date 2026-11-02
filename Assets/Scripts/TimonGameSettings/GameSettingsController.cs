using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// Controls opening and closing the game's Settings menu.
///
/// This component must stay on an active GameObject even when
/// SettingsPanel itself is hidden. This allows the Escape key
/// to open the Settings menu again.
/// </summary>
public class GameSettingsController : MonoBehaviour
{
    [Header("Settings UI")]

    // Main Settings panel that is shown and hidden with Escape.
    public GameObject settingsPanel;

    // Separate Controls panel.
    // This is closed automatically when leaving the Settings menu.
    public GameObject controlsPanel;

    // Button that receives UI focus when the Settings menu is opened.
    // This allows keyboard and gamepad navigation to work immediately.
    public GameObject firstSettingsSelected;

    // First selectable element in the Controls menu.
    // This receives keyboard/gamepad focus when Controls is opened.
    public GameObject firstControlsSelected;

    [Header("Pause Behaviour")]
    // Determines whether opening the Settings menu pauses gameplay.
    // Keeping this as a field makes the behaviour easy to change later
    // without rewriting the menu logic.
    [SerializeField] private bool pauseGameWhileSettingsOpen = true;

    [Header("Main Menu")]
    // Main Menu controller that is notified when Settings is closed.
    // This allows the Main Menu buttons to become interactive again.
    public MainMenuController mainMenuController;

    // ============ METODIT ============ //
    //
    // 1 private void Update()
    // 2 public void SelectFirstSettingsElement()
    // 2.1 public void SelectFirstControlsElement()
    // 2.2 private IEnumerator SelectFirstControlsElementNextFrame()
    // 3 private void ToggleSettings()
    // 4 private void PauseGame()
    // 5 private void ResumeGame()
    //
    // ============ METODIT ============ //


    // 1 //
    /// <summary>
    /// Unity calls Update once every frame.
    ///
    /// We check for Escape here because this GameObject remains active
    /// even while the SettingsPanel itself is hidden.
    /// </summary>
    /// 
    private void Update()
    {
        // New Input System:
        // check whether the Escape key was pressed during this frame.
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ToggleSettings();
        }
    }

    // 2 //  
    /// <summary>
    /// Selects the default UI element in the Settings menu.
    ///
    /// Selection is delayed by one frame so that the Main Menu's Submit event
    /// has finished before the Settings menu receives keyboard/gamepad focus.
    /// </summary>
    public void SelectFirstSettingsElement()
    {
        StartCoroutine(SelectFirstSettingsElementNextFrame());
    }

    // 2.1 //
    /// <summary>
    /// Selects the first keyboard/gamepad navigable element
    /// when the Controls menu is opened.
    /// </summary>
    public void SelectFirstControlsElement()
    {
        StartCoroutine(SelectFirstControlsElementNextFrame());
    }

    // 2.2 //
    private IEnumerator SelectFirstControlsElementNextFrame()
    {
        // Wait one frame so the Controls panel is fully active
        // before EventSystem tries to select an element inside it.
        yield return null;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstControlsSelected);
    }
    private IEnumerator SelectFirstSettingsElementNextFrame()
    {
        // Wait until the next frame so the previous UI Submit event is finished.
        yield return null;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstSettingsSelected);

        Debug.Log("UI selected: " + EventSystem.current.currentSelectedGameObject);
    }



    // 3 //
    /// <summary>
    /// Handles going one menu level backwards.
    ///
    /// Controls -> Settings
    /// Settings -> Main Menu
    /// Closed -> Settings
    ///
    /// This makes the Escape key behave like a Back/Cancel button
    /// instead of simply toggling all Settings UI on or off.
    /// </summary>
    private void ToggleSettings()
    {
        // If the Controls panel is currently open,
        // Escape returns one level back to the main Settings panel.
        if (controlsPanel.activeSelf)
        {
            controlsPanel.SetActive(false);
            settingsPanel.SetActive(true);
            return;
        }

        // If the main Settings panel is currently open,
        // Escape closes Settings and returns to the Main Menu.
        if (settingsPanel.activeSelf)
        {
            settingsPanel.SetActive(false);

            // Re-enable Main Menu interaction when leaving Settings.
            mainMenuController.ReturnToMainMenu();

            mainMenuController.SelectFirstMenuElement();

            ResumeGame();
            return;
        }

        // If neither panel is open, Escape opens the main Settings panel.
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(true);

        // Give keyboard/gamepad focus to the Controls button.
        SelectFirstSettingsElement();

        PauseGame();
    }

    // 3 //
    /// <summary>
    /// Pauses normal gameplay while the Settings menu is open.
    ///
    /// Time.timeScale = 0 stops most gameplay that depends on Unity's
    /// scaled game time, such as physics simulation and movement that
    /// uses Time.deltaTime.
    /// </summary>

    // 4//
    private void PauseGame()
    {
        if (pauseGameWhileSettingsOpen)
        {
            //Time.timeScale = 0f;
        }
    }
    
    // 5 //
    /// <summary>
    /// Resumes normal gameplay after the Settings menu is closed.
    /// </summary>
    private void ResumeGame()
    {
        if (pauseGameWhileSettingsOpen)
        {
            //Time.timeScale = 1f;
        }
    }
}
