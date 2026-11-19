using UnityEngine;
using System.Collections.Generic;

public class Ragdoll : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody ragBody;
    [Tooltip("Every Rigidbody the Ragdoll Wizard created. Drag them in by hand.")]
    [SerializeField] private List<Rigidbody> bones = new();

    [Header("Stability")]
    [Tooltip("Higher = joints stretch less at high speed. Unity default is 6.")]
    [SerializeField] private int solverIterations = 12;
    [Tooltip("Higher = less jitter/bounce on landing. Unity default is 1.")]
    [SerializeField] private int solverVelocityIterations = 4;

    private readonly List<Collider> boneColliders = new();

    public Transform Hips => ragBody.transform;
    public Rigidbody RagBody => ragBody;

    private readonly List<Transform> orginalParents = new();
    public bool IsActive { get; private set; }

    private void Awake()
    {
        foreach (Rigidbody rb in bones)
        {
            boneColliders.AddRange(rb.GetComponentsInChildren<Collider>());
            rb.solverIterations = solverIterations;
            rb.solverVelocityIterations = solverVelocityIterations;
        }

        SetPhysics(false);
    }

     public void Enable()
    {
        if (IsActive) return;
        if (animator == null) return;
        animator.enabled = false;

        orginalParents.Clear();
        foreach (Reparent r in reparentOnDeath)
        {
            orginalParents.Add(r.bone != null ? r.bone.parent : null);
            if (r.bone != null && r.newParent != null)
                r.bone.SetParent(r.newParent, true);
        }

        SetPhysics(true);
        IsActive = true;
    }

     public void Disable()
    {
        if (!IsActive) return;
        SetPhysics(false);

        for (int i = 0; i < reparentOnDeath.Count && i < orginalParents.Count; i++)
        {
            Transform bone = reparentOnDeath[i].bone;
            if (bone != null && orginalParents[i] != null)
                bone.SetParent(orginalParents[i], true);
        }

        if (animator != null)
            animator.enabled = true;
        IsActive = false;
    }

    public void SetVelocity(Vector3 velocity)
    {
        foreach (Rigidbody rb in bones)
        {
            rb.linearVelocity = velocity;
        }
    }

    public void AddForce(Vector3 force, Rigidbody bone = null)
    {
        Rigidbody target = bone != null ? bone : ragBody;
        target.AddForce(force, ForceMode.Impulse);
    }

    private void SetPhysics(bool on)
    {
        foreach (Rigidbody rb in bones)
        {
            rb.isKinematic = !on;
            rb.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            rb.collisionDetectionMode = on
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.ContinuousDynamic;
        }

        foreach (Collider col in boneColliders)
            col.enabled = on;
    }

    [System.Serializable]
    public struct Reparent
    {
        public Transform bone;       // skinned bone outside the ragdoll chain
        public Transform newParent;  // ragdoll bone it should ride on when dead
    }

    [Tooltip("Rigify bones that hang under control bones. Moved under a ragdoll bone on death so the mesh doesn't stretch.")]
    [SerializeField] private List<Reparent> reparentOnDeath = new();






}
