using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    private PlayerDeath playerDeath;
    public EPlayerState playerState;

    [field: SerializeField] public bool IsPlayer { get; private set; }
    [field: SerializeField] public bool IsDead { get; private set; }

    [field: Header("Health")]
    [field: SerializeField] public float HealthAmount {  get; private set; }
    [field: SerializeField] public float HealthMax { get; private set; }
    [field: SerializeField] public float HealthRegenTime { get; private set; }

    [field: Header("Fall Damage")]
    [field: SerializeField] public bool IsFallDamageEnabled { get; private set; }
    [field: SerializeField] public float FallTimeDeathThreshold { get; private set; }
    [field: SerializeField] public float FallTimeRollReduction { get; private set; }
    [field: SerializeField] public float FallTime { get; private set; }

    [field: Header("DEBUG")]
    [field: SerializeField] public float FallPercent { get; private set; }

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO playerStateChangeEvent;
    [SerializeField] private BoolEventChannelSO fallDamageEvent;

    private void OnEnable()
    {
        playerStateChangeEvent.OnEventRaised += CheckState;
        fallDamageEvent.OnEventRaised += CheckFallDamage;
    }
    private void OnDisable()
    {
        playerStateChangeEvent.OnEventRaised -= CheckState;
        fallDamageEvent.OnEventRaised -= CheckFallDamage;
    }

    private void Start()
    {
        playerDeath = GetComponent<PlayerDeath>();
        StartCoroutine(HealthRegenRoutine());
    }

    private void Update()
    {
        if(IsDead)
        {
            return;
        }


        if(playerState == EPlayerState.Falling)
        {
            FallTime += Time.deltaTime;
        }
        else if(playerState != EPlayerState.Falling)
        {
            FallTime = 0;
        }

    }

    public void TakeDamage(float damage)
    {
        HealthAmount -= damage;
        if (HealthAmount <= 0)
        {
            if(IsPlayer && playerDeath != null)
            {
                playerDeath.Die();
            }
            IsDead = true;
        }
    }
    private void CheckState(EPlayerState state)
    {
        playerState = state;
    }
    private void CheckFallDamage(bool isRolling)
    {
        if (!IsPlayer)
            return;

        float damageAmount = 0;
        float percent = 0;


        if(isRolling)
            percent = ((FallTime - FallTimeRollReduction) / FallTimeDeathThreshold) * 100;
        else
            percent = (FallTime / FallTimeDeathThreshold) * 100;


        FallPercent = percent;


        if (percent >= 100)
            damageAmount = HealthMax;
        else if (percent >= 75)
            damageAmount = 3;
        else if (percent >= 50)
            damageAmount = 2;
        else if (percent >= 30)
            damageAmount = 1;

        if (damageAmount > 0)
        {
            TakeDamage(damageAmount);
            Debug.Log("Fall Damage Taken: " + damageAmount);
        }
        else
        {
            Debug.Log("Fall Damage Taken: " + 0);
        }

    }
    //private void ColorLerp(Color targetColor, Color fromColor)
    //{
    //    currentLerpTime += Time.deltaTime * colorLerpSpeed;
    //    float perc = currentLerpTime / lerpTime;
    //    colorLerpMaterial.color = Color.Lerp(fromColor, targetColor, perc);

    //    if (currentLerpTime > lerpTime)
    //    {
    //        currentLerpTime = lerpTime;

    //        if (!lerpBack)
    //        {
    //            currentLerpTime = 0;
    //            lerpBack = true;
    //        }
    //        else if (lerpBack)
    //        {
    //            currentLerpTime = 0;
    //            gotDamaged = false;
    //            lerpBack = false;
    //        }
    //    }
    //}
    public bool IsGuardDead()
    {
        return IsDead;
    }

    bool IDamageable.IsDead()
    {
        return IsDead;
    }

    public IEnumerator HealthRegenRoutine()
    {
        while(true)
        {
            if (HealthRegenTime <= 0 || IsDead)
                yield break;

            yield return new WaitForSeconds(HealthRegenTime);
            if (HealthAmount < HealthMax)
                HealthAmount++;
        }
    }
}
