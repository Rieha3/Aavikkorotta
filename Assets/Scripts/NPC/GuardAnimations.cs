using System.Collections.Generic;
using UnityEngine;

public class GuardAnimations : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject swordHips;
    [SerializeField] private GameObject swordHand;
    [SerializeField] private Color damageColor = Color.beige;
    [SerializeField] private float damageEffectSpeed = 5f;
    private Material[] materials;
    private List<Color> colors = new();

    float lerpTime = 1;
    float currentLerpTime = 0;
    int colorIndex = 0;

    bool lerpBack;
    bool isHit = false;


    private void Start()
    {
        materials = gameObject.GetComponentInChildren<Renderer>().materials;

        foreach (var item in materials)
        {
            colors.Add(item.color);
        }
        EquipSword(false);
    }
    private void Update()
    {
        if (isHit)
        {
            ColorLerp(damageColor);
        }
    }
    private void ColorLerp(Color targetColor)
    {
        currentLerpTime += Time.deltaTime * damageEffectSpeed;
        float perc = currentLerpTime / lerpTime;
        colorIndex = 0;
        if(!lerpBack)
        {
            foreach (var item in materials)
            {
                item.color = Color.Lerp(colors[colorIndex], targetColor, perc);
                colorIndex++;
            }
        }
        else if(lerpBack)
        {
            foreach (var item in materials)
            {
                item.color = Color.Lerp(targetColor, colors[colorIndex], perc);
                colorIndex++;
            }
        }

        if (currentLerpTime > lerpTime)
        {
            currentLerpTime = lerpTime;

            if (!lerpBack)
            {
                currentLerpTime = 0;
                lerpBack = true;
            }
            else if (lerpBack)
            {
                currentLerpTime = 0;
                isHit = false;
                lerpBack = false;
            }
        }
    }

    public void EquipSword(bool state)
    {
        if(state == true)
        {
            swordHips.SetActive(false);
            swordHand.SetActive(true);
        }
        else
        {
            swordHips.SetActive(true);
            swordHand.SetActive(false);
        }
    }

    public void AttackAnimation(int index)
    {
        if(index == 1)
        {
            animator.CrossFade("AttackSide", 0.1f);
        }
        else if(index == 2)
        {
            animator.CrossFade("AttackOverhead", 0.1f);
        }
    }

    public void DamageAnimation()
    {
        isHit = true;
    }

    public void UpdateSpeed(float speed)
    {
        animator.SetFloat("Speed", speed);
    }

    public void SetLoiter(bool value)
    {
        animator.SetBool("IsLoitering", value);
    }
}
