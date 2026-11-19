using UnityEngine;

// Trigger volume. When the player walks in, it tells PlayerRespawn (via event) to respawn here from now on.
// Needs a Collider with "Is Trigger" on, on the same GameObject.
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [Tooltip("Where the player respawns. Child empty GameObject, blue arrow = facing. Empty = this object's own transform.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Off: activates once, walking back through it does nothing. On: always becomes the active checkpoint again.")]
    [SerializeField] private bool reactivate = false;

    [Header("Broadcast Events")]
    [SerializeField] private TransformEventChannelSO checkpointReachedEvent;

    private bool activated;

    private Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

    private void OnTriggerEnter(Collider other)
    {

        // Only the Player root (CharacterController) has the Player tag, ragdoll bones are Untagged.
        if (!other.CompareTag("Player"))
            return;
        if (activated && !reactivate)
            return;

        activated = true;
        checkpointReachedEvent.RaiseEvent(SpawnPoint);
    }

    // Scene view helper: green = active, yellow = not yet. Arrow shows respawn facing.
    private void OnDrawGizmos()
    {
        Gizmos.color = activated ? Color.green : Color.yellow;
        Vector3 p = SpawnPoint.position;
        Gizmos.DrawWireSphere(p, 0.3f);
        Gizmos.DrawLine(p, p + SpawnPoint.forward * 1f);
    }
}
