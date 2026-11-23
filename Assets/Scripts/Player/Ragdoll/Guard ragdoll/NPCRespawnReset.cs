using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class NPCRespawnReset : MonoBehaviour
{
   [Header("Wire in Inspector")]
    [Tooltip("On = find every Guard in the scene when the player dies. Off = only the guards in the list below.")]
    [SerializeField] private bool findGuardsAutomatically = true;
    [Tooltip("Filled automatically on death when the box above is on. Off = drag the guards in from the Hierarchy.")]
    [SerializeField] private List<Guard> guards = new();
    [Tooltip("On respawn also call NPCManager.ResetAllNPCs() (guards + civilians, team's reset). " +
             "Needs an NPC_Manager in the scene; without one it's skipped.")]
    [SerializeField] private bool useNPCManagerReset = true;

    [Header("Timing")]
    [Tooltip("Real-time seconds after death before guards are switched off. 0 = instantly. " +
             "Same as DeathScreen's Show Delay = they vanish when the panel appears.")]
    [SerializeField] private float hideDelay = 2f;

    [Header("Listening to Events")]
    [Tooltip("OnPlayerStateChanged, the same asset PlayerRespawn uses.")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private readonly List<Guard> hiddenGuards = new();
    private Coroutine hideRoutine;
    private bool waitingForRespawn;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnPlayerStateChanged;
    }

    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnPlayerStateChanged;
    }

    private void OnPlayerStateChanged(EPlayerState state)
    {
        if (state == EPlayerState.Dead)
        {
            if (waitingForRespawn)
                return; // already handling this death
            waitingForRespawn = true;

            // Search at death, not in Start, so guards spawned/added later are found too.
            // Include inactive so their playerDead is cleared as well (HideGuards still skips them).
            if (findGuardsAutomatically)
            {
                guards.Clear();
                guards.AddRange(FindObjectsByType<Guard>(FindObjectsInactive.Include));
            }

            hideRoutine = StartCoroutine(HideGuardsAfterDelay());
        }
        else if (waitingForRespawn)
        {
            // First state after Dead = the player was revived.
            waitingForRespawn = false;
            RestoreAll();
        }
    }

    private IEnumerator HideGuardsAfterDelay()
    {
        // Real time so the death slow-mo doesn't stretch it, frozen while paused.
        float waited = 0f;
        while (waited < hideDelay)
        {
            if (!PauseMenu.IsPaused)
                waited += Time.unscaledDeltaTime;
            yield return null;
        }
        hideRoutine = null;
        HideGuards();
    }

    private void HideGuards()
    {
        foreach (Guard guard in guards)
        {
            if (guard == null || !guard.gameObject.activeSelf)
                continue; // missing, or switched off by something else (e.g. ActivateGuard(false))
            if (IsKnockedDown(guard))
                continue; // don't switch a ragdoll off and on

            hiddenGuards.Add(guard);
            guard.gameObject.SetActive(false); // Guard.OnDisable → ResetGuard()
        }
    }

    private void RestoreAll()
    {
        // Respawned before Hide Delay ran out (e.g. delay longer than the respawn): reset them now.
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
            HideGuards();
        }

        foreach (Guard guard in guards)
            if (guard != null)
                guard.playerDead = false; // else seeing/hearing stays off after a guard kills you

        foreach (Guard guard in hiddenGuards)
            if (guard != null)
                guard.gameObject.SetActive(true); // Guard.OnEnable → register to NPCManager again
        hiddenGuards.Clear();

        // After the guards are switched back on = they're registered to NPCManager again,
        // so its reset reaches them too. Runs on NPCManager's next Update (it only ticks its flags).
        if (useNPCManagerReset && NPCManager.Instance != null)
        {
            if (AnyGuardKnockedDown())
                NPCManager.Instance.ResetAllCivilians(); // ResetGuard would teleport the ragdoll → civilians only
            else
                NPCManager.Instance.ResetAllNPCs();
        }
    }

    private bool AnyGuardKnockedDown()
    {
        foreach (Guard guard in guards)
            if (guard != null && IsKnockedDown(guard))
                return true;
        return false;
    }

    private static bool IsKnockedDown(Guard guard)
    {
        GuardKnockdown knockdown = guard.GetComponent<GuardKnockdown>();
        return knockdown != null && knockdown.IsDown;
    }

}
