using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Audio;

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


    public float mouseSensitivity = 1f;
    [Header("Controls")]
    public Slider mouseSensitivitySlider;

    [Header("Audio")]
    // Main Audio Mixer used to control the volume of entire audio groups
    // instead of changing individual AudioSource components.
    public AudioMixer mainAudioMixer;

    public Slider musicVolumeSlider;
    public Slider soundVolumeSlider;

    [Header("Panels")]
    // The separate Controls settings panel.
    // This panel is hidden by default and shown when the player
    // presses the Controls button.
    public GameObject controlsPanel;





    // ============ METODIT ============ //
    //
    // 1 public void    SetResolution(int resolutionIndex)
    // 2 public void    SetDisplayMode(int displayModeIndex)
    // 3 public void    SetFPSCap(int fpsCapIndex)
    // 4 public void    SetVSync(bool vSyncEnabled)
    // 5 public void    SetGraphicsQuality(int qualityIndex)
    // 6 public void    SetMusicVolume(float volume)
    // 7 public void    SetSoundVolume(float volume)
    // 8 public void    SetMouseSensitivity(float sensitivity)
    // 9 private void   SaveMouseSensitivity()
    // 10 private void  LoadMouseSensitivity()
    // 11 private void  Start()
    // 12 private void  SaveMusicVolume()
    // 13 private void  LoadMusicVolume()
    // 14 private void  SaveSoundVolume()
    // 15 private void  LoadSoundVolume()
    // 16 private void  SaveVSync()
    // 17 private void  LoadVSync()
    // 18 private void  SaveFPSCap()
    // 19 private void  LoadFPSCap()
    // 20 private void  SaveDisplayMode()
    // 21 private void  LoadDisplayMode()
    // 22 private void  SaveResolution()
    // 23 private void  LoadResolution()
    // 24 private void  SaveGraphicsQuality()
    // 25 private void  LoadGraphicsQuality()
    // 26 public void   OpenControls()
    // 27 public void   CloseControls()
    // 28 public void   CloseSettings()
    //
    // ============ METODIT ============ ///



    // 1 //
    /// <summary>
    /// 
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

        // Persist the selected resolution so that it is restored
        // the next time the game starts.
        SaveResolution();
    }

    // 2 //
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

        // Persist the selected display mode so that it is restored
        // the next time the game starts.
        SaveDisplayMode();

    }

    // 3 //
    /// <summary>
    /// Sets the application's target frame rate based on the
    /// selected option in the FPS Cap dropdown.
    ///
    /// Dropdown option order:
    /// 0 = 30 FPS
    /// 1 = 60 FPS
    /// 2 = 120 FPS
    /// 3 = 144 FPS
    /// 4 = 165 FPS
    /// 5 = 240 FPS
    /// 6 = Unlimited
    /// </summary>
    /// <param name="fpsCapIndex">
    /// Index of the selected FPS cap option in the dropdown.
    /// </param>
    public void SetFPSCap(int fpsCapIndex)
    {
        // Convert the dropdown index into the corresponding FPS limit.
        switch (fpsCapIndex)
        {
            case 0:
                Application.targetFrameRate = 30;
                break;

            case 1:
                Application.targetFrameRate = 60;
                break;

            case 2:
                Application.targetFrameRate = 120;
                break;

            case 3:
                Application.targetFrameRate = 144;
                break;

            case 4:
                Application.targetFrameRate = 165;
                break;

            case 5:
                Application.targetFrameRate = 240;
                break;

            case 6:
                // -1 tells Unity not to impose a target frame-rate limit.
                Application.targetFrameRate = -1;
                break;

            default:
                // Protect against an unexpected dropdown index.
                Debug.LogWarning("Invalid FPS cap index: " + fpsCapIndex);
                return;
        }

        // Log the requested FPS cap for easier testing and debugging.
        Debug.Log(
            "FPS cap changed to: " +
            (Application.targetFrameRate == -1
                ? "Unlimited"
                : Application.targetFrameRate + " FPS")
        );

        // Persist the selected FPS cap so that the same option
        // can be restored the next time the game starts.
        SaveFPSCap();
    }

    // 4 //
    /// <summary>
    /// Enables or disables vertical synchronization.
    ///
    /// When VSync is enabled, Unity synchronizes frame presentation
    /// with the monitor's refresh rate. In that case, the FPS cap
    /// may no longer behave as the primary frame-rate limiter.
    /// </summary>
    /// <param name="isEnabled">
    /// True when the VSync toggle is enabled, otherwise false.
    /// </param>
    public void SetVSync(bool isEnabled)
    {
        // Unity uses vSyncCount to control vertical synchronization.
        // 0 = VSync disabled
        // 1 = Synchronize to every vertical blank of the display.
        QualitySettings.vSyncCount = isEnabled ? 1 : 0;

        // Log the current state for testing and debugging.
        Debug.Log("VSync changed to: " + (isEnabled ? "On" : "Off"));

        // Persist the new VSync setting so it is restored
        // the next time the game starts.
        SaveVSync();
    }

    // 5 //
    /// <summary>
    /// Changes Unity's active graphics quality preset based on the
    /// selected option in the Graphics Quality dropdown.
    ///
    /// The dropdown contains only the PC presets:
    /// 0 = Low
    /// 1 = Medium
    /// 2 = High
    /// 3 = Very High
    /// 4 = Ultra
    ///
    /// In Project Settings -> Quality, these presets are located after
    /// the existing Mobile and PC levels, so their Unity quality indices
    /// are 2 through 6.
    /// </summary>
    /// <param name="qualityIndex">
    /// Index of the selected option in the Graphics Quality dropdown.
    /// </param>
    public void SetGraphicsQuality(int qualityIndex)
    {
        // Convert the dropdown index into the corresponding Unity
        // Quality Settings index.
        //
        // Dropdown:
        // 0 = Low
        // 1 = Medium
        // 2 = High
        // 3 = Very High
        // 4 = Ultra
        //
        // Unity Quality Settings:
        // 2 = Low
        // 3 = Medium
        // 4 = High
        // 5 = Very High
        // 6 = Ultra
        int unityQualityIndex = qualityIndex + 1;

        // Safety check:
        // ensures that the calculated Unity quality index actually exists.
        if (unityQualityIndex < 0 || unityQualityIndex >= QualitySettings.names.Length)
        {
            Debug.LogWarning(
                "Invalid graphics quality index. Dropdown index: "
                + qualityIndex
                + ", Unity quality index: "
                + unityQualityIndex
            );

            return;
        }

        // Apply the selected Unity quality preset immediately.
        QualitySettings.SetQualityLevel(unityQualityIndex, true);

        // Log the actual Unity quality preset name for testing and debugging.
        Debug.Log(
            "Graphics quality changed to: "
            + QualitySettings.names[unityQualityIndex]
        );

        // Persist the selected graphics quality so that it is restored
        // the next time the game starts.
        SaveGraphicsQuality();
    }

    // 6 //
    /// <summary>
    /// Changes the volume of the Music Audio Mixer group.
    ///
    /// The UI slider provides a linear value between 0 and 1,
    /// while Unity's Audio Mixer volume is controlled in decibels (dB).
    /// Therefore the slider value is converted logarithmically to decibels.
    /// </summary>
    /// <param name="volume">
    /// Linear slider value from 0 (silent) to 1 (full volume).
    /// </param>
    public void SetMusicVolume(float volume)
    {
        // A logarithmic conversion cannot use zero because log10(0)
        // is undefined. Clamp the slider value to a very small positive
        // number before converting it to decibels.
        float safeVolume = Mathf.Max(volume, 0.0001f);

        // Convert the linear slider range (0–1) into decibels.
        //
        // Examples:
        // 1.0  ->   0 dB
        // 0.5  ->  -6 dB
        // 0.1  -> -20 dB
        //
        // Multiplying log10 by 20 is the standard conversion from a
        // linear amplitude ratio to decibels.
        float volumeInDecibels = Mathf.Log10(safeVolume) * 20f;

        // Send the calculated dB value to the exposed MusicVolume
        // parameter in MainAudioMixer.
        mainAudioMixer.SetFloat("MusicVolume", volumeInDecibels);

        // Log the result for testing and debugging.
        Debug.Log(
            "Music volume changed to: "
            + volume.ToString("F2")
            + " ("
            + volumeInDecibels.ToString("F1")
            + " dB)"
        );

        // Persist the new music volume so it is restored
        // the next time the game starts.
        SaveMusicVolume();
    }

    // 7 //
    /// <summary>
    /// Changes the volume of the Sound Audio Mixer group.
    ///
    /// The UI slider provides a linear value between 0 and 1,
    /// while Unity's Audio Mixer volume is controlled in decibels (dB).
    /// Therefore the slider value is converted logarithmically to decibels.
    /// </summary>
    /// <param name="volume">
    /// Linear slider value from 0 (silent) to 1 (full volume).
    /// </param>
    public void SetSoundVolume(float volume)
    {
        // A logarithmic conversion cannot use zero because log10(0)
        // is undefined. Clamp the slider value to a very small positive
        // number before converting it to decibels.
        float safeVolume = Mathf.Max(volume, 0.0001f);

        // Convert the linear slider range (0–1) into decibels.
        //
        // Examples:
        // 1.0  ->   0 dB
        // 0.5  ->  -6 dB
        // 0.1  -> -20 dB
        float volumeInDecibels = Mathf.Log10(safeVolume) * 20f;

        // Send the calculated dB value to the exposed SoundVolume
        // parameter in MainAudioMixer.
        mainAudioMixer.SetFloat("SoundVolume", volumeInDecibels);

        // Log the result for testing and debugging.
        Debug.Log(
            "Sound volume changed to: "
            + volume.ToString("F2")
            + " ("
            + volumeInDecibels.ToString("F1")
            + " dB)"
        );

        // Persist the new sound volume so it is restored
        // the next time the game starts.
        SaveSoundVolume();
    }

    // 8 //
    /// <summary>
    /// Stores the mouse sensitivity selected in the Settings menu.
    ///
    /// This method currently stores the value only inside SettingsManager.
    /// Later, the player/camera controller will read this value and use it
    /// when converting mouse movement into camera rotation.
    /// </summary>
    /// <param name="sensitivity">
    /// Mouse sensitivity multiplier selected with the UI slider.
    /// </param>
    public void SetMouseSensitivity(float sensitivity)
    {
        // Store the selected sensitivity value so that the player/camera
        // controller can read and use it for mouse-look rotation.
        mouseSensitivity = sensitivity;

        // Log the current value for testing and debugging.
        Debug.Log(
            "Mouse sensitivity changed to: "
            + mouseSensitivity.ToString("F2")
        );

        // Persist the new sensitivity value so it is available
        // the next time the game is started.
        SaveMouseSensitivity();
    }

    // 9 //
    /// <summary>
    /// Saves the current mouse sensitivity value to PlayerPrefs.
    ///
    /// PlayerPrefs is suitable here because this is a small local user setting
    /// that should persist between game sessions.
    /// </summary>
    private void SaveMouseSensitivity()
    {
        PlayerPrefs.SetFloat("MouseSensitivity", mouseSensitivity);

        // PlayerPrefs.Save() forces the current values to be written to disk.
        PlayerPrefs.Save();
    }

    // 10 //
    /// <summary>
    /// Loads the previously saved mouse sensitivity when this
    /// SettingsManager starts.
    ///
    /// If the player has never saved a sensitivity value before,
    /// the default value 1.0 is used.
    /// </summary>
    private void LoadMouseSensitivity()
    {
        // Load the saved value. The second argument (1f) is the default
        // value used when no saved setting exists yet.
        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 1f);

        // Update the slider without triggering its OnValueChanged event.
        // Loading a saved value should not behave like a new user-made change.
        mouseSensitivitySlider.SetValueWithoutNotify(mouseSensitivity);

        Debug.Log(
            "Mouse sensitivity loaded: "
            + mouseSensitivity.ToString("F2")
        );
    }

    // 11 //
    /// <summary>
    /// Unity calls Start once when this component becomes active.
    ///
    /// This is used to load saved settings and synchronize
    /// the Settings UI with the stored values.
    /// </summary>
    private void Start()
    {
        // Restore the player's saved settings when the SettingsManager starts.
        LoadMouseSensitivity();
        LoadMusicVolume();
        LoadSoundVolume();
        LoadVSync();
        LoadFPSCap();
        LoadDisplayMode();
        LoadResolution();
        LoadGraphicsQuality();
    }

    // 12 //
    /// <summary>
    /// Saves the current music volume slider value to PlayerPrefs
    /// so the setting persists between game sessions.
    /// </summary>
    private void SaveMusicVolume()
    {
        PlayerPrefs.SetFloat("MusicVolume", musicVolumeSlider.value);
        PlayerPrefs.Save();
    }

    // 13 //
    /// <summary>
    /// Loads the previously saved music volume.
    ///
    /// If no saved value exists yet, full volume (1.0) is used.
    /// The loaded value is applied both to the UI slider and Audio Mixer.
    /// </summary>
    private void LoadMusicVolume()
    {
        // Read the saved linear volume value.
        float savedVolume = PlayerPrefs.GetFloat("MusicVolume", 1f);

        // Update the slider without triggering its OnValueChanged event.
        // This prevents loading a setting from unnecessarily saving it again.
        musicVolumeSlider.SetValueWithoutNotify(savedVolume);

        // Convert the stored linear value (0–1) into decibels.
        float safeVolume = Mathf.Max(savedVolume, 0.0001f);
        float volumeInDecibels = Mathf.Log10(safeVolume) * 20f;

        // Apply the loaded volume directly to the Music mixer group.
        mainAudioMixer.SetFloat("MusicVolume", volumeInDecibels);

        Debug.Log(
            "Music volume loaded: "
            + savedVolume.ToString("F2")
        );
    }

    // 14 //
    /// <summary>
    /// Saves the current sound volume slider value to PlayerPrefs
    /// so the setting persists between game sessions.
    /// </summary>
    private void SaveSoundVolume()
    {
        PlayerPrefs.SetFloat("SoundVolume", soundVolumeSlider.value);
        PlayerPrefs.Save();
    }

    // 15 //
    /// <summary>
    /// Loads the previously saved sound volume.
    ///
    /// If no saved value exists yet, full volume (1.0) is used.
    /// The loaded value is applied both to the UI slider and Audio Mixer.
    /// </summary>
    private void LoadSoundVolume()
    {
        // Read the saved linear volume value.
        float savedVolume = PlayerPrefs.GetFloat("SoundVolume", 1f);

        // Update the slider without triggering its OnValueChanged event.
        // This prevents loading the setting from unnecessarily saving it again.
        soundVolumeSlider.SetValueWithoutNotify(savedVolume);

        // Convert the stored linear value (0–1) into decibels.
        float safeVolume = Mathf.Max(savedVolume, 0.0001f);
        float volumeInDecibels = Mathf.Log10(safeVolume) * 20f;

        // Apply the loaded volume directly to the Sound mixer group.
        mainAudioMixer.SetFloat("SoundVolume", volumeInDecibels);

        Debug.Log(
            "Sound volume loaded: "
            + savedVolume.ToString("F2")
        );
    }

    // 16 //
    /// <summary>
    /// Saves the current VSync setting to PlayerPrefs
    /// so it persists between game sessions.
    /// </summary>
    private void SaveVSync()
    {
        // PlayerPrefs cannot store bool values directly,
        // so true is stored as 1 and false as 0.
        PlayerPrefs.SetInt(
            "VSync",
            vSyncToggle.isOn ? 1 : 0
        );

        PlayerPrefs.Save();
    }

    // 17 //
    /// <summary>
    /// Loads the previously saved VSync setting.
    ///
    /// PlayerPrefs stores the setting as an integer:
    /// 0 = VSync disabled
    /// 1 = VSync enabled
    /// </summary>
    private void LoadVSync()
    {
        // If no saved value exists yet, VSync is enabled by default.
        bool savedVSync = PlayerPrefs.GetInt("VSync", 1) == 1;

        // Update the toggle without triggering its OnValueChanged event.
        vSyncToggle.SetIsOnWithoutNotify(savedVSync);

        // Apply the loaded setting to Unity.
        QualitySettings.vSyncCount = savedVSync ? 1 : 0;

        Debug.Log(
            "VSync loaded: "
            + (savedVSync ? "On" : "Off")
        );
    }

    // 18 //
    /// <summary>
    /// Saves the currently selected FPS cap option.
    ///
    /// We save the dropdown index rather than the actual FPS value,
    /// because the index maps directly to the options shown in the UI.
    /// </summary>
    private void SaveFPSCap()
    {
        PlayerPrefs.SetInt("FPSCap", fpsCapDropdown.value);

        PlayerPrefs.Save();
    }

    // 19 //
    /// <summary>
    /// Loads the previously saved FPS cap setting.
    ///
    /// The saved value is the index of the FPS Cap dropdown.
    /// If no saved value exists yet, index 1 is used,
    /// which corresponds to 60 FPS in the current dropdown.
    /// </summary>
    private void LoadFPSCap()
    {
        // Load the saved dropdown index.
        // Default value 1 corresponds to 60 FPS.
        int savedFPSCapIndex = PlayerPrefs.GetInt("FPSCap", 1);

        // Update the dropdown without triggering its OnValueChanged event.
        fpsCapDropdown.SetValueWithoutNotify(savedFPSCapIndex);

        // Apply the corresponding frame-rate limit.
        switch (savedFPSCapIndex)
        {
            case 0:
                Application.targetFrameRate = 30;
                break;
            case 1:
                Application.targetFrameRate = 60;
                break;
            case 2:
                Application.targetFrameRate = 120;
                break;
            case 3:
                Application.targetFrameRate = 144;
                break;
            case 4:
                Application.targetFrameRate = 165;
                break;
            case 5:
                Application.targetFrameRate = 240;
                break;
            case 6:
                // -1 means that Unity does not impose an FPS limit.
                Application.targetFrameRate = -1;
                break;
        }

        Debug.Log(
            "FPS cap loaded: "
            + (Application.targetFrameRate == -1
                ? "Unlimited"
                : Application.targetFrameRate + " FPS")
        );
    }

    // 20 //
    /// <summary>
    /// Saves the currently selected display mode.
    ///
    /// We save the dropdown index because it maps directly to:
    /// 0 = Exclusive Fullscreen
    /// 1 = Borderless Fullscreen
    /// 2 = Windowed
    /// </summary>
    private void SaveDisplayMode()
    {
        PlayerPrefs.SetInt("DisplayMode", displayModeDropdown.value);

        PlayerPrefs.Save();
    }

    // 21 //
    /// <summary>
    /// Loads the previously saved display mode.
    ///
    /// The saved value is the index of the Display Mode dropdown:
    /// 0 = Exclusive Fullscreen
    /// 1 = Borderless Fullscreen
    /// 2 = Windowed
    ///
    /// If no saved value exists yet, Borderless Fullscreen is used.
    /// </summary>
    private void LoadDisplayMode()
    {
        // Load the saved dropdown index.
        // Default value 1 corresponds to Borderless Fullscreen.
        int savedDisplayModeIndex = PlayerPrefs.GetInt("DisplayMode", 1);

        // Update the dropdown without triggering its OnValueChanged event.
        displayModeDropdown.SetValueWithoutNotify(savedDisplayModeIndex);

        // Apply the corresponding Unity fullscreen mode.
        switch (savedDisplayModeIndex)
        {
            case 0:
                Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
                break;

            case 1:
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                break;

            case 2:
                Screen.fullScreenMode = FullScreenMode.Windowed;
                break;

            default:
                // Protect against an invalid value stored in PlayerPrefs.
                Debug.LogWarning(
                    "Invalid saved display mode index: "
                    + savedDisplayModeIndex
                );
                return;
        }

        Debug.Log(
            "Display mode loaded: "
            + Screen.fullScreenMode
        );
    }

    // 22 //
    /// <summary>
    /// Saves the currently selected screen resolution.
    ///
    /// We save the dropdown index because it maps directly to the
    /// supportedResolutions array and the Resolution dropdown options.
    /// </summary>
    private void SaveResolution()
    {
        PlayerPrefs.SetInt("Resolution", resolutionDropdown.value);

        PlayerPrefs.Save();
    }

    // 23 //
    /// <summary>
    /// Loads the previously saved screen resolution.
    ///
    /// The saved value is the index of the Resolution dropdown.
    /// If no saved value exists yet, index 1 is used,
    /// which corresponds to 1920 × 1080 in the current setup.
    /// </summary>
    private void LoadResolution()
    {
        // Load the saved dropdown index.
        // Default value 1 corresponds to 1920 × 1080.
        int savedResolutionIndex = PlayerPrefs.GetInt("Resolution", 1);

        // Safety check in case the available resolution list is
        // changed later but an old saved value still exists.
        if (savedResolutionIndex < 0 ||
            savedResolutionIndex >= supportedResolutions.Length)
        {
            Debug.LogWarning(
                "Invalid saved resolution index: "
                + savedResolutionIndex
            );

            savedResolutionIndex = 1;
        }

        // Update the dropdown without triggering OnValueChanged.
        resolutionDropdown.SetValueWithoutNotify(savedResolutionIndex);

        // Get the width and height belonging to the saved option.
        Vector2Int savedResolution =
            supportedResolutions[savedResolutionIndex];

        // Apply the resolution while preserving the currently selected
        // fullscreen/window mode.
        Screen.SetResolution(
            savedResolution.x,
            savedResolution.y,
            Screen.fullScreenMode
        );

        Debug.Log(
            "Resolution loaded: "
            + savedResolution.x
            + " x "
            + savedResolution.y
        );
    }

    // 24 //
    /// <summary>
    /// Saves the currently selected graphics quality option.
    ///
    /// We store the dropdown index rather than Unity's internal quality index,
    /// because the dropdown is the stable user-facing setting.
    /// </summary>
    private void SaveGraphicsQuality()
    {
        PlayerPrefs.SetInt(
            "GraphicsQuality",
            graphicsQualityDropdown.value
        );

        PlayerPrefs.Save();
    }

    // 25 //
    /// <summary>
    /// Loads the previously saved graphics quality setting.
    ///
    /// The saved value is the index of the Graphics Quality dropdown.
    /// If no saved value exists yet, index 2 is used,
    /// which corresponds to High in the current dropdown.
    /// </summary>
    private void LoadGraphicsQuality()
    {
        // Load the saved dropdown index.
        // Default value 2 corresponds to High.
        int savedQualityIndex =
            PlayerPrefs.GetInt("GraphicsQuality", 2);

        // Protect against an invalid value left in PlayerPrefs if the
        // dropdown options are changed later.
        if (savedQualityIndex < 0 ||
            savedQualityIndex >= graphicsQualityDropdown.options.Count)
        {
            Debug.LogWarning(
                "Invalid saved graphics quality index: "
                + savedQualityIndex
            );

            savedQualityIndex = 2;
        }

        // Update the dropdown without triggering its OnValueChanged event.
        graphicsQualityDropdown.SetValueWithoutNotify(savedQualityIndex);

        // Apply the loaded setting using the same method that is used
        // when the player changes the dropdown manually.
        SetGraphicsQuality(savedQualityIndex);
    }

    // 26 //
    /// <summary>
    /// Opens the Controls settings view.
    ///
    /// At this stage the method only confirms that the Controls button
    /// is connected correctly. The actual controls/rebinding panel
    /// will be added next.
    /// </summary>
    /// <summary>
    /// Opens the Controls settings view.
    ///
    /// The main Settings panel is hidden and the separate Controls panel
    /// is shown. This gives the Controls menu its own screen.
    /// </summary>
    public void OpenControls()
    {
        // Hide the main Settings menu.
        gameObject.SetActive(false);

        // Show the Controls settings menu.
        controlsPanel.SetActive(true);
    }

    // 27 //
    /// <summary>
    /// Closes the Controls settings view and returns
    /// to the main Settings menu.
    /// </summary>
    public void CloseControls()
    {
        // Hide the Controls settings panel.
        controlsPanel.SetActive(false);

        // Show the main Settings panel again.
        gameObject.SetActive(true);
    }

    // 28 //
    /// <summary>
    /// Closes the main Settings menu.
    ///
    /// This method hides the SettingsPanel itself.
    /// Later, if the game has a separate pause menu or main menu,
    /// this can also be extended to return the player there.
    /// </summary>
    public void CloseSettings()
    {
        // Hide the main Settings menu.
        gameObject.SetActive(false);
    }

    // 29 //
    /// <summary>
    /// Applies and saves the current settings.
    ///
    /// Most settings are already applied immediately when their UI value changes.
    /// This method forces PlayerPrefs to be written to disk when the player
    /// presses the Apply button.
    /// </summary>
    public void ApplySettings()
    {
        // Force all currently stored PlayerPrefs values to be written to disk.
        PlayerPrefs.Save();

        Debug.Log("Settings applied and saved.");
    }
}