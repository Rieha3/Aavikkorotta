
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Knocks a guard down into a ragdoll. Step 3: he only falls and lies still.
public class GuardKnockdown : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Ragdoll ragdoll;
    [SerializeField] private NavMeshAgent agent;
    [Tooltip("The guard root's own Rigidbody, NOT a ragdoll bone. Frozen while down.")]
    [SerializeField] private Rigidbody rootBody;
    [Tooltip("Guard, FieldOfView, Hearing, RotateObject")]
    [SerializeField] private List<Behaviour> pauseWhileDown = new();
    [Tooltip("The guard's main capsule collider.")]
    [SerializeField] private List<Collider> disableWhileDown = new();

    [Header("Debug")]
    [SerializeField] private float debugForce = 300f;

    public bool IsDown { get; private set; }

    private bool rootWasKinematic;

    // Call this from whatever hits the guard. hitBone = null -> force goes on the hips.
    public void Knockdown(Vector3 force, Rigidbody hitBone = null)
    {
        if (IsDown)
        {
            // Kicked while lying: just push the body some more.
            ragdoll.AddForce(force, hitBone);
            return;
        }
        IsDown = true;

        // 1. Momentum, read before the agent is turned off.
        Vector3 velocity = agent.enabled ? agent.velocity : Vector3.zero;

        // 2. Stop navigation and AI.
        if (agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
        agent.enabled = false;

        //foreach (Behaviour b in pauseWhileDown)
        //    if (b != null) b.enabled = false;
        foreach (Collider c in disableWhileDown)
            if (c != null) c.enabled = false;

        // 3. Freeze the root's own Rigidbody, or it falls through the floor without its capsule.
        if (rootBody != null)
        {
            rootBody.linearVelocity = Vector3.zero;
            rootWasKinematic = rootBody.isKinematic;
            rootBody.isKinematic = true;
        }

        // 4. Go limp, keep momentum, apply the hit.
        ragdoll.Enable();
        ragdoll.SetVelocity(velocity);
        ragdoll.AddForce(force, hitBone);
    }

    [ContextMenu("Debug Knockdown (push backwards)")]
    public void DebugKnockdown()
    {
        Knockdown(-transform.forward * debugForce + Vector3.up * debugForce * 0.3f);
    }
}