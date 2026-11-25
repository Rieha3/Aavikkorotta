using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Turns the player into a ragdoll when PlayerDied is raised.
public class PlayerDeath : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Ragdoll ragdoll;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private SkinnedMeshRenderer headRenderer;
    [Tooltip("Player's Health. Revive() refills it. Can be empty if you only die with the K key.")]
    [SerializeField] private Health health;

    [Tooltip("Every gameplay script that must stop on death. See the checklist in the dev note.")]
    [SerializeField] private List<Behaviour> disableOnDeath = new();

    [Tooltip("Renderers hidden in first person (e.g. head set to Shadows Only) that must be visible to the death camera.")]
    [SerializeField] private List<Renderer> showOnDeath = new();

    [Header("Debug")]
    [SerializeField] private bool debugKillKey = true;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;

    [Header("Listening to Events")]
    [SerializeField] private VoidEventChannelSO playerDiedEvent;

    public bool IsDead { get; private set; }

    // What showOnDeath renderers were before death (e.g. ShadowsOnly), so Revive can put them back.
    private readonly List<ShadowCastingMode> originalShadowModes = new();

    private void OnEnable()
    {
        playerDiedEvent.OnEventRaised += Die;
    }

    private void OnDisable()
    {
        playerDiedEvent.OnEventRaised -= Die;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (debugKillKey && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            playerDiedEvent.RaiseEvent();
    }
#endif

    public void Die()
    {
        if (IsDead)
            return;
        IsDead = true;

        headRenderer.shadowCastingMode = ShadowCastingMode.On;

        // 1. Read velocity BEFORE disabling the controller. A disabled CC reports zero.
        Vector3 deathVelocity = characterController.velocity;

        // 2. Tell everyone via the existing state system (InputController turns input off).
        changePlayerStateEvent.RaiseEvent(EPlayerState.Dead);

        // 3.Stop all gameplay scripts.
        //foreach (Behaviour b in disableOnDeath)
        //    if (b != null)
        //        b.enabled = false;

        // CharacterController is a Collider, not a Behaviour, so it has its own line.
        characterController.enabled = false;

        // 4. Show parts that were hidden in first person (remember how they were).
        originalShadowModes.Clear();
        foreach (Renderer r in showOnDeath)
        {
            originalShadowModes.Add(r != null ? r.shadowCastingMode : ShadowCastingMode.On);
            if (r != null)
                r.shadowCastingMode = ShadowCastingMode.On;
        }

        // 5. Go limp and keep the momentum.
        ragdoll.Enable();
        ragdoll.SetVelocity(deathVelocity);
    }

    // Undo Die() in reverse order and put the player at position/rotation.
    public void Revive(Vector3 position, Quaternion rotation)
    {
        if (!IsDead)
            return;

        headRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

        // 1. Stop the ragdoll. Disable() re-parents the stuck bones and turns the Animator back on.
        ragdoll.Disable();

        // 2. Teleport WHILE the CharacterController is still off; an enabled CC overrides transform moves.
        characterController.transform.SetPositionAndRotation(position, rotation);
        characterController.enabled = true;

        // 3. Hide the first-person parts again.
        for (int i = 0; i < showOnDeath.Count && i < originalShadowModes.Count; i++)
            if (showOnDeath[i] != null)
                showOnDeath[i].shadowCastingMode = originalShadowModes[i];

        // 4. Full health.
        if (health != null)
            health.Revive();

        IsDead = false;

        // 5. Back to Idle: InputController turns input on, DeathCamera hands the camera back.
        changePlayerStateEvent.RaiseEvent(EPlayerState.Idle);
    }
}