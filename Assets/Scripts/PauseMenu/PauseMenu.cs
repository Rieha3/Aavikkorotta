using UnityEngine;
using UnityEngine.InputSystem; // Uusi Input System - tätä tarvitaan Keyboard.current -kutsua varten

// Tämä skripti liitetään "PauseManager"-nimiseen GameObjectiin.
// Se hoitaa pelin pysäyttämisen ja jatkamisen sekä pause-paneelin näyttämisen.
public class PauseMenu : MonoBehaviour
{
    [Header("Raahaa tähän PausePanel-objekti Inspectorista")]
    public GameObject pauseMenuUI;

    // Kertoo onko peli tällä hetkellä pausella
    private bool isPaused = false;

    void Update()
    {
        // P-näppäin toimii pikanäppäimenä pausen avaamiseen/sulkemiseen.
        // (Vaihdetaan tämä myöhemmin Esc:iin - silloin riittää vaihtaa
        // .pKey tilalle .escapeKey)
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    // Kutsutaan kun peli pysäytetään
    public void Pause()
    {
        pauseMenuUI.SetActive(true);   // Näytä pause-paneeli
        Time.timeScale = 0f;            // Pysäyttää kaiken ajasta riippuvan liikkeen ja fysiikan
        AudioListener.pause = true;     // Mykistää/pysäyttää pelin äänet (valinnainen mutta suositeltu)
        isPaused = true;
    }

    // Kutsutaan kun peliä jatketaan - liitä tämä Resume-napin OnClick()-tapahtumaan
    public void Resume()
    {
        pauseMenuUI.SetActive(false);   // Piilota pause-paneeli
        Time.timeScale = 1f;             // Palauttaa normaalin ajan kulun
        AudioListener.pause = false;     // Palauttaa äänet
        isPaused = false;
    }

    // Liitä tämä Quit-napin OnClick()-tapahtumaan
    public void QuitGame()
    {
        Debug.Log("Peli suljetaan...");
        Application.Quit();

        // HUOM: Application.Quit() ei toimi Unity Editorissa (Play Mode),
        // vain valmiissa buildissa. Tämä on normaalia ja odotettua.
    }
}