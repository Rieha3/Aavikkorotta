using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameSceneName;

    // MainMenuScenessä oleva GameSettingsController-popup.
    // Tämä pidetään aluksi pois päältä ja aktivoidaan Settings-painikkeesta.
    [SerializeField] private GameObject gameSettingsPopup;

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>
    /// Avaa Game Settings -valikon Main Menun päälle.
    /// </summary>
    public void OpenSettings()
    {
        gameSettingsPopup.SetActive(true);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}