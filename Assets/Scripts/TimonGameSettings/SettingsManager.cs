using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsManager : MonoBehaviour
{
    // Supported screen resolutions.
    // The array order must match the options shown in ResolutionDropdown.
    private readonly Vector2Int[] supportedResolutions =
    {
    new Vector2Int(1280, 720),
    new Vector2Int(1920, 1080),
    new Vector2Int(2560, 1440),
    new Vector2Int(3840, 2160)
    };

    [Header("Display")]
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown displayModeDropdown;
    public TMP_Dropdown fpsCapDropdown;
    public Toggle vSyncToggle;
    public TMP_Dropdown graphicsQualityDropdown;

    [Header("Audio")]
    public Slider musicVolumeSlider;
    public Slider soundVolumeSlider;

    [Header("Controls")]
    public Slider mouseSensitivitySlider;


    /// <summary>
    /// Changes the game's screen resolution based on the selected
    /// option in the Resolution dropdown.
    /// </summary>
    /// <param name="resolutionIndex">
    /// Index of the selected resolution in the dropdown.
    /// </param>
    /// <summary>
    /// Changes the game's screen resolution based on the selected
    /// option in the Resolution dropdown.
    /// </summary>
    /// <param name="resolutionIndex">
    /// Index of the selected resolution in the dropdown.
    /// </param>
    public void SetResolution(int resolutionIndex)
    {
        // Safety check:
        // prevents an invalid dropdown index from causing an array error.
        if (resolutionIndex < 0 || resolutionIndex >= supportedResolutions.Length)
        {
            Debug.LogWarning("Invalid resolution index: " + resolutionIndex);
            return;
        }

        // Get the width and height that correspond to the selected dropdown option.
        Vector2Int selectedResolution = supportedResolutions[resolutionIndex];

        // Keep the current fullscreen mode when changing only the resolution.
        Screen.SetResolution(
            selectedResolution.x,
            selectedResolution.y,
            Screen.fullScreenMode
        );

        //The resolution change will be applied immediately, but the dropdown will not update automatically.
        Debug.Log(
        "Resolution changed to " +
        selectedResolution.x +
        " x " +
        selectedResolution.y
        );
    }

    /// <summary>
    /// Changes the window/display mode based on the selected
    /// option in the Display Mode dropdown.
    /// 
    /// Dropdown option order:
    /// 0 = Exclusive Fullscreen
    /// 1 = Borderless Fullscreen
    /// 2 = Windowed
    /// </summary>
    /// <param name="displayModeIndex">
    /// Index of the selected display mode in the dropdown.
    /// </param>
    public void SetDisplayMode(int displayModeIndex)
    {
        // Convert the dropdown index into Unity's corresponding fullscreen mode.
        switch (displayModeIndex)
        {
            case 0:
                // True exclusive fullscreen.
                // The game takes exclusive control of the display.
                Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
                break;

            case 1:
                // Borderless fullscreen window.
                // Visually fullscreen, but behaves like a borderless desktop window.
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                break;

            case 2:
                // Normal resizable/windowed application window.
                Screen.fullScreenMode = FullScreenMode.Windowed;
                break;

            default:
                // Protect against an unexpected dropdown index.
                Debug.LogWarning("Invalid display mode index: " + displayModeIndex);
                return;
        }

        // Log the selected Unity fullscreen mode to make testing easier.
        Debug.Log("Display mode changed to: " + Screen.fullScreenMode);
    }
}