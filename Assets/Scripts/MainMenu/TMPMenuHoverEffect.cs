using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TMPMenuHoverEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private TMP_Text text;

    [Header("Highlight")]
    [Tooltip("Päällä: myös pelkkä hiiren hover korostaa napin, vaikka nappi ei ole valittuna. " +
             "Pidä POIS, jos napissa on MenuButtonHover (se valitsee napin hoverilla), " +
             "jolloin hiiri, nuolet, WASD ja gamepad käyttävät samaa tilaa.")]
    [SerializeField] private bool highlightOnPointerHover = false;

    [Header("Material")]
    [Tooltip("Asettaa tekstin materiaalin Face Colorin valkoiseksi tämän tekstin omassa " +
             "materiaali-instanssissa. Silloin lopullinen väri tulee pelkästään tämän skriptin " +
             "väreistä (Normal Color / Hover Color), eikä materiaalin Face Color sekoitu siihen. " +
             "Muihin teksteihin tämä ei vaikuta.")]
    [SerializeField] private bool overrideMaterialFaceColor = true;

    [Header("Animation")]
    [SerializeField] private float transitionSpeed = 10f;

    [Header("Color")]
    [SerializeField] private bool useColorChange = true;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = Color.yellow;

    [Header("Scale")]
    [SerializeField] private bool useScaleChange = true;
    [SerializeField] private float normalScale = 1f;
    [SerializeField] private float hoverScale = 1.1f;

    [Header("Outline / Glow")]
    [SerializeField] private bool useOutline = true;
    [SerializeField] private Color normalOutlineColor = Color.black;
    [SerializeField] private Color hoverOutlineColor = Color.yellow;
    [SerializeField] private float normalOutlineWidth = 0f;
    [SerializeField] private float hoverOutlineWidth = 0.2f;

    [Header("Pulse")]
    [SerializeField] private bool usePulse = false;
    [SerializeField] private float pulseAmount = 0.03f;
    [SerializeField] private float pulseSpeed = 4f;

    [Header("Letter Spacing")]
    [SerializeField] private bool useSpacing = false;
    [SerializeField] private float normalSpacing = 0f;
    [SerializeField] private float hoverSpacing = 5f;

    private bool isHovered;
    private bool highlighted;

    // Nappi (Selectable), jonka valintaa seurataan. Löytyy tältä objektilta tai sen vanhemmilta,
    // joten skripti toimii sekä napissa että napin lapsiobjektissa.
    private Selectable selectable;

    private Material materialInstance;

    private Color currentTextColor;
    private Color targetTextColor;

    private Color currentOutlineColor;
    private Color targetOutlineColor;

    private float currentOutlineWidth;
    private float targetOutlineWidth;

    private float currentSpacing;
    private float targetSpacing;

    private Vector3 targetScale;
    private Vector3 baseTargetScale;

    private void Awake()
    {
        if (text == null)
            text = GetComponentInChildren<TMP_Text>();

        selectable = GetComponentInParent<Selectable>();

        if (selectable == null)
            Debug.LogWarning("TMPMenuHoverEffect: Selectable (Button) ei löytynyt. " +
                             "Korostus ei seuraa valintaa, vain hoveria (jos Highlight On Pointer Hover on päällä).", this);

        materialInstance = Instantiate(text.fontMaterial);
        text.fontMaterial = materialInstance;

        // TMP: lopullinen väri = text.color x materiaalin Face Color.
        // Asetetaan Face Color valkoiseksi, jolloin vain text.color vaikuttaa.
        if (overrideMaterialFaceColor)
            materialInstance.SetColor(ShaderUtilities.ID_FaceColor, Color.white);

        currentTextColor = normalColor;
        targetTextColor = normalColor;

        currentOutlineColor = normalOutlineColor;
        targetOutlineColor = normalOutlineColor;

        currentOutlineWidth = normalOutlineWidth;
        targetOutlineWidth = normalOutlineWidth;

        currentSpacing = normalSpacing;
        targetSpacing = normalSpacing;

        targetScale = Vector3.one * normalScale;
        baseTargetScale = targetScale;

        // Ei ylikirjoiteta tekstin omaa väriä, jos värinmuutos ei ole käytössä
        if (useColorChange)
            text.color = normalColor;
    }

    // Kun valikko suljetaan (paneeli kytketään pois), nappi palautetaan heti normaalitilaan,
    // jotta se ei näy korostettuna, kun valikko avataan uudestaan.
    private void OnDisable()
    {
        ResetToNormalImmediate();
    }

    private void OnDestroy()
    {
        if (materialInstance != null)
            Destroy(materialInstance);
    }

    private void Update()
    {
        // Korostus seuraa napin valintaa suoraan EventSystemistä (hiiri, nuolet, WASD ja gamepad).
        bool shouldHighlight = IsSelected() || (highlightOnPointerHover && isHovered);

        if (shouldHighlight != highlighted)
        {
            highlighted = shouldHighlight;

            if (highlighted) ApplyHoverState();
            else ApplyNormalState();
        }

        if (highlighted && usePulse)
        {
            float pulse =
                Mathf.Sin(Time.unscaledTime * pulseSpeed)
                * pulseAmount;

            targetScale = baseTargetScale * (1f + pulse);
        }

        if (useColorChange)
        {
            currentTextColor = Color.Lerp(
                currentTextColor,
                targetTextColor,
                Time.unscaledDeltaTime * transitionSpeed);

            text.color = currentTextColor;
        }

        if (useScaleChange)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                targetScale,
                Time.unscaledDeltaTime * transitionSpeed);
        }

        if (useSpacing)
        {
            currentSpacing = Mathf.Lerp(
                currentSpacing,
                targetSpacing,
                Time.unscaledDeltaTime * transitionSpeed);

            text.characterSpacing = currentSpacing;
        }

        if (useOutline)
        {
            currentOutlineColor = Color.Lerp(
                currentOutlineColor,
                targetOutlineColor,
                Time.unscaledDeltaTime * transitionSpeed);

            currentOutlineWidth = Mathf.Lerp(
                currentOutlineWidth,
                targetOutlineWidth,
                Time.unscaledDeltaTime * transitionSpeed);

            materialInstance.SetColor(
                ShaderUtilities.ID_OutlineColor,
                currentOutlineColor);

            materialInstance.SetFloat(
                ShaderUtilities.ID_OutlineWidth,
                currentOutlineWidth);
        }
    }

    private bool IsSelected()
    {
        EventSystem es = EventSystem.current;

        return es != null &&
               selectable != null &&
               es.currentSelectedGameObject == selectable.gameObject;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    private void ApplyHoverState()
    {
        targetTextColor = hoverColor;

        baseTargetScale =
            Vector3.one * hoverScale;

        targetScale = baseTargetScale;

        targetOutlineColor = hoverOutlineColor;
        targetOutlineWidth = hoverOutlineWidth;

        targetSpacing = hoverSpacing;
    }

    private void ApplyNormalState()
    {
        targetTextColor = normalColor;

        targetScale =
            Vector3.one * normalScale;

        targetOutlineColor =
            normalOutlineColor;

        targetOutlineWidth =
            normalOutlineWidth;

        targetSpacing =
            normalSpacing;
    }

    // Palauttaa kaiken heti normaalitilaan ilman siirtymää
    private void ResetToNormalImmediate()
    {
        isHovered = false;
        highlighted = false;

        if (text == null || materialInstance == null) return;

        ApplyNormalState();

        currentTextColor = targetTextColor;
        currentOutlineColor = targetOutlineColor;
        currentOutlineWidth = targetOutlineWidth;
        currentSpacing = targetSpacing;

        if (useColorChange)
            text.color = currentTextColor;

        if (useScaleChange)
            transform.localScale = targetScale;

        if (useSpacing)
            text.characterSpacing = currentSpacing;

        if (useOutline)
        {
            materialInstance.SetColor(ShaderUtilities.ID_OutlineColor, currentOutlineColor);
            materialInstance.SetFloat(ShaderUtilities.ID_OutlineWidth, currentOutlineWidth);
        }
    }
}