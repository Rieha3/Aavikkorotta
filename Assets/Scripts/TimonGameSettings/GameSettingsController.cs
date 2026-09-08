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
        }
        else
        {
            // Always enter the Settings menu through its main panel.
            controlsPanel.SetActive(false);
            settingsPanel.SetActive(true);
        }
    }
}
