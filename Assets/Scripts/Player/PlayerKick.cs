using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// When the player enters the Kicking state, waits until the foot is out,
// then checks a sphere in front of the player and knocks down any guard inside it.
public class PlayerKick : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [Tooltip("The same channel AnimationController listens to (On Player State Changed Event).")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Tooltip("The object that turns to face where the player moves (RotateBodyToMoveDir's Player Rig).")]
    [SerializeField] private Transform kickOrigin;

    [Header("Hit")]
    [Tooltip("Seconds from the start of the kick until the foot is out.")]
    [SerializeField] private float hitDelay = 0.25f;
    [SerializeField] private float reach = 1.0f;
    [SerializeField] private float height = 0.8f;
    [SerializeField] private float radius = 0.6f;
    [Tooltip("Guard (standing guards) + Ragdoll (lying guards).")]
    [SerializeField] private LayerMask hitLayers;

    [Header("Force")]
    [SerializeField] private float kickForce = 300f;
    [SerializeField] private float kickLift = 100f;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnStateChanged;
    }

    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnStateChanged;
    }

    private void OnStateChanged(EPlayerState state)
    {
        if (state == EPlayerState.Kicking)
            StartCoroutine(KickRoutine());
    }

    private IEnumerator KickRoutine()
    {
        yield return new WaitForSeconds(hitDelay);

        Collider[] hits = Physics.OverlapSphere(KickCenter(), radius, hitLayers);

        // One guard can have many colliders inside the sphere. Kick each guard only once.
        HashSet<GuardKnockdown> kicked = new();
        foreach (Collider hit in hits)
        {
            GuardKnockdown guard = hit.GetComponentInParent<GuardKnockdown>();
            if (guard == null || !kicked.Add(guard))
                continue;

            Vector3 force = kickOrigin.forward * kickForce + Vector3.up * kickLift;
            Rigidbody bone = guard.IsDown ? hit.attachedRigidbody : null;
            //guard.Knockdown(force, bone);
        }
    }

    private Vector3 KickCenter()
    {
        return kickOrigin.position + kickOrigin.forward * reach + Vector3.up * height;
    }

    private void OnDrawGizmosSelected()
    {
        if (kickOrigin == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(KickCenter(), radius);
    }
}