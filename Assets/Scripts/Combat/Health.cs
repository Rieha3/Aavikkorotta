using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [field: SerializeField] public bool IsPlayer { get; private set; }
    [field: SerializeField] public float HealthAmount {  get; private set; }
    [field: SerializeField] public float HealthRegenPerSecondv { get; private set; }
    [field: SerializeField] public bool IsDead { get; private set; }

    private PlayerDeath playerDeath;

    private bool gotDamaged = false;

    private float currentLerpTime = 0;
    private float lerpTime = 1f;
    private bool lerpBack = false;

    // Changes everyone with the same material...
    public Material colorLerpMaterial;
    private Color origColor;
    public float colorLerpSpeed = 3f;

    private void Start()
    {
        if(!IsPlayer)
            origColor = colorLerpMaterial.color;

        playerDeath = GetComponent<PlayerDeath>();
    }

    private void Update()
    {
        if(IsPlayer || IsDead)
        {
            return;
        }
        if (gotDamaged && !lerpBack)
        {
            ColorLerp(Color.red, origColor);
        }
        else if (lerpBack)
        {
            ColorLerp(origColor, Color.red);
        }
    }

    public void TakeDamage(float damage)
    {
        HealthAmount -= damage;
        gotDamaged = true;
        if (HealthAmount <= 0)
        {
            if(IsPlayer && playerDeath != null)
            {
                playerDeath.Die();
            }
            IsDead = true;
        }
    }
    private void ColorLerp(Color targetColor, Color fromColor)
    {
        currentLerpTime += Time.deltaTime * colorLerpSpeed;
        float perc = currentLerpTime / lerpTime;
        colorLerpMaterial.color = Color.Lerp(fromColor, targetColor, perc);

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
                gotDamaged = false;
                lerpBack = false;
            }
        }
    }
    public bool IsGuardDead()
    {
        return IsDead;
    }

    bool IDamageable.IsDead()
    {
        return IsDead;
    }
}
