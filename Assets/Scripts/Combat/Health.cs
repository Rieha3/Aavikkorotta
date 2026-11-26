using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private CinemachineVolumeSettings volumeSettings;
    private PlayerDeath playerDeath;
    public EPlayerState playerState;
    private Vignette vignette;

    [field: SerializeField] public bool IsPlayer { get; private set; }
    [field: SerializeField] public bool IsDead { get; private set; }

    [field: Header("Health")]
    [field: SerializeField] public float HealthAmount {  get; private set; }
    [field: SerializeField] public float HealthMax { get; private set; }
    [field: SerializeField] public float HealthRegenTime { get; private set; }

    [field: Header("Fall Damage")]
    [field: SerializeField] public bool IsFallDamageEnabled { get; private set; }

    [field: SerializeField] public float FallTimeDeathThreshold { get; private set; }

    [field: SerializeField] public float FallTimeHighDmgPercent { get; private set; }
    [field: SerializeField] public float FallTimeMedDmgPercent { get; private set; }
    [field: SerializeField] public float FallTimeLowDmgPercent { get; private set; }

    [field: SerializeField] public float FallTimeRollReduction { get; private set; }
    [field: SerializeField] public float FallTime { get; private set; }

    [field: Header("DEBUG")]
    [field: SerializeField] public float FallPercent { get; private set; }

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO playerStateChangeEvent;
    [SerializeField] private BoolEventChannelSO fallDamageEvent;

    private IEnumerator healthRegenRoutine;
    private float healthRegenTimer = 0;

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

    private void OnDestroy()
    {
        vignette.intensity.value = 0;
    }

    private void Start()
    {
        playerDeath = GetComponent<PlayerDeath>();

        if (volumeSettings.Profile.TryGet(out Vignette vignette))
        {
            this.vignette = vignette;
            this.vignette.intensity.overrideState = true;
        }

        healthRegenRoutine = HealthRegenRoutine();
        StartCoroutine(healthRegenRoutine);

        if(Debugger.Instance != null)
            Debugger.Instance.UpdatePlayerHealth(HealthAmount);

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

        UpdateDamageEffect();
    }

    private void UpdateDamageEffect()
    {
        if(vignette != null)
        {
            float vignetteAmount = (1f - Mathf.InverseLerp(0, HealthMax, HealthAmount));
            vignette.intensity.value = vignetteAmount;
        }
    }

    public void TakeDamage(float damage)
    {
        if (IsDead)
            return;

        HealthAmount -= damage;
        healthRegenTimer = 0;

        if(AudioManager.Instance != null)
            AudioManager.Instance.PlaySFXAtPosition("hurt", transform.position, true);

        //AudioManager.Instance.PlaySFXAtPosition("", transform.position);

        if(IsPlayer && Debugger.Instance != null)
        {
            Debugger.Instance.UpdatePlayerHealth(HealthAmount);
        }
        if (HealthAmount <= 0)
        {
            HealthAmount = 0;
            if(IsPlayer && playerDeath != null)
            {
                StopCoroutine(healthRegenRoutine);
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

        if (!IsFallDamageEnabled)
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
        else if (percent >= FallTimeHighDmgPercent)
            damageAmount = HealthMax * 0.75f;
        else if (percent >= FallTimeMedDmgPercent)
            damageAmount = HealthMax * 0.5f;
        else if (percent >= FallTimeLowDmgPercent)
            damageAmount = HealthMax * 0.25f;

        if (damageAmount > 0)
        {
            TakeDamage(damageAmount);
            //Debug.Log("Fall Damage Taken: " + damageAmount);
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
    // Called by PlayerDeath.Revive(). Undoes what TakeDamage did at 0 HP.
    public void Revive()
    {
        HealthAmount = HealthMax;
        IsDead = false;
        FallTime = 0;          // stale fall time would deal fall damage on the first landing
        healthRegenTimer = 0;

        // The regen loop exits on death (yield break), so start a fresh one.
        StopCoroutine(healthRegenRoutine);
        healthRegenRoutine = HealthRegenRoutine();
        StartCoroutine(healthRegenRoutine);

        if (IsPlayer && Debugger.Instance != null)
            Debugger.Instance.UpdatePlayerHealth(HealthAmount);
    }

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

            healthRegenTimer += Time.deltaTime;
            if(healthRegenTimer >=  HealthRegenTime)
            {
                if (HealthAmount < HealthMax)
                {
                    HealthAmount++;
                    if(Debugger.Instance != null)
                        Debugger.Instance.UpdatePlayerHealth(HealthAmount);
                }
                healthRegenTimer = 0;
            }
            yield return new WaitForFixedUpdate();
        }
    }

    public void BreakSomething(Vector3 playerPos)
    {
        
    }
}
