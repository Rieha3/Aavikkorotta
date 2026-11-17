using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class InputRebindController : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Rebinding UI")]
    [SerializeField] private TMP_Text jumpKeyText;

    [Header("Rebinding Button")]
    [SerializeField] private Button jumpRebindButton;

    // Painikkeen alkuperäinen väri tallennetaan,
    // jotta se voidaan palauttaa näppäimen valinnan jälkeen.
    private Color originalButtonColor;

    // Viittaus Jump-toimintoon, jonka näppäinsidontaa muutamme.
    private InputAction jumpAction;

    // Tallentaa käynnissä olevan näppäimenvaihto-operaation.
    // Null tarkoittaa, ettei vaihtoa ole käynnissä.
    private InputActionRebindingExtensions.RebindingOperation rebindingOperation;

    /// <summary>
    /// Etsii testikäyttöön tarkoitetusta Input Actions -assetista
    /// Player-toimintoryhmän Jump-toiminnon.
    /// </summary>
    private void Start()
    {
        jumpAction = inputActions.FindAction("Player/Jump");

        if (jumpAction == null)
        {
            Debug.LogError("Jump-toimintoa ei löytynyt!");
            return;
        }

        Debug.Log("Jump löytyi: " + jumpAction.name);
        // Binding 0 on tässä testissä näppäimistön Space.
        // Muut bindingit kuuluvat peliohjaimille.
        string currentBinding = jumpAction.GetBindingDisplayString(0);

        Debug.Log("Jump-näppäin: " + currentBinding);

        // Tallennetaan painikkeen alkuperäinen väri.
        originalButtonColor = jumpRebindButton.image.color;

        // Rekisteröidään Jump-toiminnolle tapahtumankäsittelijä.
        // Tämä suoritetaan, kun Jump-toiminto aktivoituu.
        jumpAction.performed += OnJumpPerformed;

        // Otetaan Jump-toiminto käyttöön myös ennen
        // ensimmäistä näppäimenvaihtoa.
        jumpAction.Enable();
    }

    /// <summary>
    /// Käynnistää Jump-toiminnon näppäinsidonnan vaihtamisen.
    ///
    /// Unity odottaa seuraavaa näppäimistön painallusta
    /// ja korvaa sillä Jump-toiminnon ensimmäisen bindingin.
    ///
    /// Muutos tehdään ajonaikaisena override-muutoksena.
    /// Alkuperäinen Input Actions -assetti ei muutu.
    /// </summary>
    public void StartJumpRebinding()
    {
        // Ei käynnistetä toista vaihtoa edellisen ollessa kesken.
        if (rebindingOperation != null)
        {
            return;
        }

        if (jumpAction == null)
        {
            Debug.LogError("Jump-toimintoa ei ole alustettu!");
            return;
        }

        // Estetään Jump-toiminnon suorittaminen
        // uuden näppäimen valinnan aikana.
        jumpAction.Disable();

        jumpKeyText.fontSize = 36;
        // Ilmoitetaan käyttäjälle, että ohjelma odottaa
        // uuden näppäimen painamista.
        jumpKeyText.text = "Press a key...";
        // Keltainen ilmaisee, että uusi näppäin odottaa valintaa.
        jumpRebindButton.image.color = Color.yellow;

        // Käynnistetään Unityn oma interaktiivinen rebinding.
        rebindingOperation = jumpAction.PerformInteractiveRebinding(0)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .OnComplete(operation =>
            {
                // Vapautetaan rebinding-operaation resurssit.
                operation.Dispose();
                // Merkitään operaatio päättyneeksi.
                rebindingOperation = null;

                // Otetaan Jump-toiminto takaisin käyttöön.
                jumpAction.Enable();
                // Päivitetään painikkeeseen uusi näppäin.
                // Binding 0 on testissämme näppäimistön näppäin.
                jumpKeyText.fontSize = 56;
                jumpKeyText.text = jumpAction.GetBindingDisplayString(0);
                // Palautetaan painikkeen alkuperäinen väri.
                jumpRebindButton.image.color = originalButtonColor;

                // Tulostetaan uusi näppäinsidonta.
                Debug.Log(
                    "Jump uusi näppäin: " +
                    jumpAction.GetBindingDisplayString(0)
                );
            })
            .Start();
    }

    

    /// <summary>
    /// Kutsutaan, kun Jump-toiminnon näppäintä painetaan.
    /// Testaamme näin, että uusi binding ohjaa oikeaa InputActionia.
    /// </summary>
    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        Debug.Log("JUMP TOIMII! Näppäin: " +
                  jumpAction.GetBindingDisplayString(0));
    }

    /// <summary>
    /// Unity kutsuu tätä, kun GameObject tuhotaan.
    /// Keskeyttää mahdollisen keskeneräisen näppäimenvaihdon
    /// ja vapauttaa sen käyttämät resurssit.
    /// </summary>
    private void OnDestroy()
    {
        if (rebindingOperation != null)
        {
            rebindingOperation.Cancel();
            rebindingOperation.Dispose();
            rebindingOperation = null;
        }

        if (jumpAction != null)
        {
            jumpAction.performed -= OnJumpPerformed;
            jumpAction.Disable();
        }
    }
}
