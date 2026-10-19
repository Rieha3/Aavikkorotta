using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class TMPMenuHoverEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("References")]
    [SerializeField] private TMP_Text text;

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
    private bool isSelected;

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

        materialInstance = Instantiate(text.fontMaterial);
        text.fontMaterial = materialInstance;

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

        text.color = normalColor;
    }

    private void Update()
    {
        
        bool active = isHovered || isSelected;

        if (active && usePulse)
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

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        ApplyHoverState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;

        if (!isSelected)
            ApplyNormalState();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        ApplyHoverState();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;

        if (!isHovered)
            ApplyNormalState();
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
}
