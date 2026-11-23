using System.Collections;
using UnityEngine;

// Brings the player back after death: waits respawnDelay, then PlayerDeath.Revive() at spawnPoint.
// Lives on a scene object (not the Player prefab) so it can reference the scene's spawn point.
public class PlayerRespawn : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private PlayerDeath playerDeath;
    [Tooltip("Empty GameObject in the scene. Blue arrow = the way the player faces after respawn.")]
    [SerializeField] private Transform spawnPoint;

    [Header("Timing")]
    [Tooltip("Real-time seconds from death to respawn. DeathCamera slow-mo takes ~1.7 s, so keep this above that.")]
    [SerializeField] private float respawnDelay = 3f;
    [Tooltip("On: no timer. The DeathScreen's Continue button respawns the player.")]
    [SerializeField] private bool waitForContinue = false;

    [Header("Listening to Events")]
    [Tooltip("The channel PlayerState BROADCASTS on (onPlayerStateChangedEvent), same one DeathCamera uses.")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Tooltip("Raised by Checkpoint triggers. Can be empty: then you always respawn at the starting Spawn Point.")]
    [SerializeField] private TransformEventChannelSO checkpointReachedEvent;

    private Coroutine respawnRoutine;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnPlayerStateChanged;
        if (checkpointReachedEvent != null)
            checkpointReachedEvent.OnEventRaised += OnCheckpointReached;
    }

    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnPlayerStateChanged;
        if (checkpointReachedEvent != null)
            checkpointReachedEvent.OnEventRaised -= OnCheckpointReached;
    }

    // A checkpoint was reached: respawn there from now on.
    private void OnCheckpointReached(Transform checkpointSpawn)
    {
        spawnPoint = checkpointSpawn;
        Debug.Log($"Checkpoint reached: {checkpointSpawn.name}");
    }

    private void OnPlayerStateChanged(EPlayerState state)
    {
        if (state != EPlayerState.Dead || respawnRoutine != null || waitForContinue)
            return;
        respawnRoutine = StartCoroutine(RespawnAfterDelay(respawnDelay));
    }
    public void RespawnNow()
    {
        if (!playerDeath.IsDead || respawnRoutine != null)
            return;
        respawnRoutine = StartCoroutine(RespawnAfterDelay(0f));
    }

    private IEnumerator RespawnAfterDelay(float delay)
    {
        // Real time (slow-mo must not stretch the wait), but frozen while paused.
        float waited = 0f;
        while (waited < delay)
        {
            if (!PauseMenu.IsPaused)
                waited += Time.unscaledDeltaTime;
            yield return null; // Wait for the next frame in real time
        }

        respawnRoutine = null;
        playerDeath.Revive(spawnPoint.position, spawnPoint.rotation);
    }
}
