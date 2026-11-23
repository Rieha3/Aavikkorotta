using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

// Optional third-person death camera. Listens for the player entering the Dead state,
// takes over Cinemachine priority, frames the ragdoll's hips, plays a short slow motion.
// Nothing else references this script; remove the DeathCam object and the game still works.
[RequireComponent(typeof(CinemachineCamera))]
public class DeathCamera : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Ragdoll playerRagdoll;

    [Header("Priority")]
    [Tooltip("While alive. Below normalCamera/rollCamera (PlayerLook uses 10 / -10).")]
    [SerializeField] private int livePriority = -20;
    [Tooltip("On death. Must beat 10.")]
    [SerializeField] private int deathPriority = 20;

    [Header("Slow motion")]
    [SerializeField, Range(0.05f, 1f)] private float slowMoScale = 0.3f;
    [Tooltip("Real-time seconds held at slow-mo before easing back.")]
    [SerializeField] private float slowMoDuration = 1.2f;
    [Tooltip("Real-time seconds to ease back to normal speed.")]
    [SerializeField] private float returnDuration = 0.5f;

    [Header("Listening to Events")]
    [Tooltip("The channel PlayerState BROADCASTS on (its onPlayerStateChangedEvent), not the change-request channel.")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private CinemachineCamera cam;
    private float defaultFixedDeltaTime;
    private bool triggered;

    private void Awake()
    {
        cam = GetComponent<CinemachineCamera>();
        defaultFixedDeltaTime = Time.fixedDeltaTime;
        cam.Priority = livePriority;
    }

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnPlayerStateChanged;
    }

    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnPlayerStateChanged;
        SetTimeScale(1f); // never leave the game stuck in slow-mo
    }

    private void OnPlayerStateChanged(EPlayerState state)
    {
        // Leaving Dead (respawn): give the camera back and reset for the next death.
        if (state != EPlayerState.Dead)
        {
            if (triggered)
            {
                triggered = false;
                StopAllCoroutines();
                SetTimeScale(1f);
                cam.Priority = livePriority;
            }
            return;
        }

        if (triggered)
            return;
        triggered = true; // once per life, even if Dead gets raised again

        cam.Follow = playerRagdoll.Hips;
        cam.LookAt = playerRagdoll.Hips;
        cam.PreviousStateIsValid = false; // snap to the body, no flying through walls
        cam.Priority = deathPriority;

        StopAllCoroutines();
        StartCoroutine(SlowMotion());
    }

    private IEnumerator SlowMotion()
    {
        SetTimeScale(slowMoScale);

        // Realtime: WaitForSeconds would itself be slowed by timeScale.
        float held = 0f;
        while (held < slowMoDuration)
        {
            if (!PauseMenu.IsPaused)
                held += Time.unscaledDeltaTime;
            yield return null;
        }

        float t = 0f;
        while (t < returnDuration)
        {
            // Don't fight the pause menu: it owns timeScale while paused.
            if (!PauseMenu.IsPaused)
            {
                t += Time.unscaledDeltaTime;
                SetTimeScale(Mathf.Lerp(slowMoScale, 1f, t / returnDuration));
            }
            yield return null;
        }

        SetTimeScale(1f);
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        // Scale the physics step with time, or the ragdoll stutters in slow-mo.
        Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
    }
}