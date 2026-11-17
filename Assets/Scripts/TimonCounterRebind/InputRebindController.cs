using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.InputSystem.InputActionRebindingExtensions;
public enum ControlType
{
    Button,
    Composite,
}

public class InputRebindController : MonoBehaviour
{
    [Header("Variables")]
    [SerializeField] private ControlType controlType;
    [SerializeField] private string inputString;
    [SerializeField] private int bindingIndex = 0;

    [Header("Input Actions")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Rebinding UI")]
    [SerializeField] private TMP_Text keyText;

    [Header("Rebinding Button")]
    [SerializeField] private Button rebindButton;

    // Painikkeen alkuperäinen väri tallennetaan,
    // jotta se voidaan palauttaa näppäimen valinnan jälkeen.
    private Color originalButtonColor;

    // Viittaus Jump-toimintoon, jonka näppäinsidontaa muutamme.
    private InputAction action;

    // Tallentaa käynnissä olevan näppäimenvaihto-operaation.
    // Null tarkoittaa, ettei vaihtoa ole käynnissä.
    private InputActionRebindingExtensions.RebindingOperation rebindingOperation;

    /// <summary>
    /// Etsii testikäyttöön tarkoitetusta Input Actions -assetista
    /// Player-toimintoryhmän Jump-toiminnon.
    /// </summary>
    private void Start()
    {
        action = inputActions.FindAction("Player/" + inputString);

        if (action == null)
        {
            Debug.LogError("toimintoa ei löytynyt!");
            return;
        }

        Debug.Log("Toiminto löytyi: " + action.name);
        // Binding 0 on tässä testissä näppäimistön Space.
        // Muut bindingit kuuluvat peliohjaimille.
        string currentBinding = action.GetBindingDisplayString(bindingIndex);

        Debug.Log("Toiminto-näppäin: " + currentBinding);

        // Tallennetaan painikkeen alkuperäinen väri.
        originalButtonColor = rebindButton.image.color;

        // Rekisteröidään Jump-toiminnolle tapahtumankäsittelijä.
        // Tämä suoritetaan, kun Jump-toiminto aktivoituu.

        // Otetaan Jump-toiminto käyttöön myös ennen
        // ensimmäistä näppäimenvaihtoa.
        action.Enable();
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
    public void StartRebinding()
    {
        // Ei käynnistetä toista vaihtoa edellisen ollessa kesken.
        if (rebindingOperation != null)
        {
            return;
        }

        if (action == null)
        {
            Debug.LogError("Toimintoa ei ole alustettu!");
            return;
        }

        // Estetään Jump-toiminnon suorittaminen
        // uuden näppäimen valinnan aikana.
        action.Disable();

        //keyText.fontSize = 36;
        // Ilmoitetaan käyttäjälle, että ohjelma odottaa
        // uuden näppäimen painamista.
        keyText.text = "Press a key";
        // Keltainen ilmaisee, että uusi näppäin odottaa valintaa.
        rebindButton.image.color = Color.yellow;

        // Käynnistetään Unityn oma interaktiivinen rebinding.

        if(controlType == ControlType.Composite)
        {
            rebindingOperation = action.PerformInteractiveRebinding()
                .WithTargetBinding(bindingIndex)
                .OnMatchWaitForAnother(.1f)
                .OnComplete(operation => RebindComplete())
                .Start();
        }
        else if(controlType == ControlType.Button)
        {
            rebindingOperation = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .OnComplete(operation => RebindComplete())
                .Start();
        }
    }

    private void RebindComplete()
    {
        // Vapautetaan rebinding-operaation resurssit.
        rebindingOperation.Dispose();
        // Merkitään operaatio päättyneeksi.
        rebindingOperation = null;

        // Otetaan toiminto takaisin käyttöön.
        action.Enable();
        // Päivitetään painikkeeseen uusi näppäin.
        // Binding 0 on testissämme näppäimistön näppäin.
        //keyText.fontSize = 56;
        keyText.text = action.GetBindingDisplayString(bindingIndex);
        // Palautetaan painikkeen alkuperäinen väri.
        rebindButton.image.color = originalButtonColor;

        // Tulostetaan uusi näppäinsidonta.
        Debug.Log(
            $"Uusi {inputString} näppäin: " +
            action.GetBindingDisplayString(bindingIndex)
        );
    }



    /// <summary>
    /// Kutsutaan, kun Jump-toiminnon näppäintä painetaan.
    /// Testaamme näin, että uusi binding ohjaa oikeaa InputActionia.
    /// </summary>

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
    }
}
