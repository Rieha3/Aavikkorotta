
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class CounterRebindDemo : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private Button rebindButton;

    // Laskurin nykyinen arvo.
    private int counter = 0;

    // Laskuria ohjaava näppäin. Aluksi F.
    private Key currentKey = Key.F;

    // True, kun odotamme käyttäjältä uutta näppäintä.
    private bool waitingForKey = false;

    private void Start()
    {
        rebindButton.onClick.AddListener(StartRebinding);
        UpdateUI();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Odotetaan uuden näppäimen valintaa.
        if (waitingForKey)
        {
            foreach (Key key in System.Enum.GetValues(typeof(Key)))
            {
                if (key == Key.None)
                    continue;

                if (keyboard[key].wasPressedThisFrame)
                {
                    currentKey = key;
                    waitingForKey = false;

                    rebindButton.image.color = Color.white;
                    UpdateUI();
                    return;
                }
            }

            return;
        }

        // Kasvatetaan laskuria valitulla näppäimellä.
        if (keyboard[currentKey].wasPressedThisFrame)
        {
            counter++;
            UpdateUI();
        }
    }

    private void StartRebinding()
    {
        waitingForKey = true;

        keyText.text = "Press a key...";
        rebindButton.image.color = Color.yellow;
    }

    private void UpdateUI()
    {
        counterText.text = counter.ToString();
        keyText.text = currentKey.ToString();
    }
}
