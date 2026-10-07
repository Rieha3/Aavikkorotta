using UnityEngine;
using UnityEngine.InputSystem;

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

    [Header("Pause Behaviour")]
    // Determines whether opening the Settings menu pauses gameplay.
    // Keeping this as a field makes the behaviour easy to change later
    // without rewriting the menu logic.
    [SerializeField] private bool pauseGameWhileSettingsOpen = true;


    // ============ METODIT ============ //
    //
    // 1 private void Update()
    // 2 private void ToggleSettings()
    // 3 private void PauseGame()
    // 4 private void ResumeGame()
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
    /// Opens or closes the Settings menu.
    ///
    /// If Settings is currently open, both SettingsPanel and ControlsPanel
    /// are closed. If Settings is closed, the main SettingsPanel is opened.
    /// </summary>
    private void ToggleSettings()
    {
        // Check whether either Settings screen is currently visible.
        bool settingsAreOpen =
            settingsPanel.activeSelf || controlsPanel.activeSelf;

        if (settingsAreOpen)
        {
            // Close every Settings-related panel.
            settingsPanel.SetActive(false);
            controlsPanel.SetActive(false);

            // Resume gameplay when leaving the Settings menu.
            ResumeGame();
        }
        else
        {
            // Always enter the Settings menu through its main panel.
            controlsPanel.SetActive(false);
            settingsPanel.SetActive(true);

            // Pause normal gameplay while the Settings menu is open.
            PauseGame();
        }
    }

    // 3 //
    /// <summary>
    /// Pauses normal gameplay while the Settings menu is open.
    ///
    /// Time.timeScale = 0 stops most gameplay that depends on Unity's
    /// scaled game time, such as physics simulation and movement that
    /// uses Time.deltaTime.
    /// </summary>
    
    
    private void PauseGame()
    {
        if (pauseGameWhileSettingsOpen)
        {
            Time.timeScale = 0f;
        }
    }
    
    // 4 //
    /// <summary>
    /// Resumes normal gameplay after the Settings menu is closed.
    /// </summary>
    private void ResumeGame()
    {
        if (pauseGameWhileSettingsOpen)
        {
            Time.timeScale = 1f;
        }
    }
}
