# Guard Ragdoll & Stagger.

Project: Aavikkorotta
Status: **planned**, written 2026-11-04. None of these scripts are in the project yet. Add them by hand.
Scope: a kick knocks a guard down into a ragdoll. The guard lies there for a moment, **gets back up**, and the AI carries on. Guards are never killed, only staggered.
Not in scope: an *active* ragdoll (wobble and catch yourself with physics, joint motors). That's a separate 1–3 week job.
Replaces: §9 "guard ragdoll + `GuardDeath.cs`" in [[Death ragdoll and death camera - dev note]]. `GuardDeath` is **not** needed.
Related: [[Death ragdoll and death camera - dev note]] (the `Ragdoll` component and the Rigify fixes come from there)

Estimate: **~3–5 days of code + however long the get-up animations take**
- Ragdoll Builder + `Ragdoll` on the guard + reparent list: ½–1 day (faster now, because the player taught us the Rigify problems)
- `Ragdoll.Disable()` + `GuardKnockdown` knock down and lie still: ½–1 day
- Getting up with a pose blend (placeholder, straight into IDLE): 1 day
- Real get-up animations + face up/down: 1–2 days, **after the animations exist**
- Tuning: ~1 day

---

## 0. What's in the project right now (checked 2026-11-04)

| Thing | Value | Why it matters |
|---|---|---|
| Prefab | `Assets/Prefabs/NPCs/Guard.prefab` | work here, in Prefab Mode |
| Test scene | `Assets/Scenes/Bazaar_Maz_Guard_Test.unity` | the only scene with guards; `Inside_Castle` has none |
| Model | `Assets/Animations/NPC/ANIMATED_CHAR.fbx`, nested under the Guard root | the Animator sits on this model object, not on the root |
| Rig | **Generic, Rigify** (`DEF-` / `ORG-` / `MCH-` + controls) | same as the player, so expect the same split hierarchy and the same stuck bones |
| Animator clips | only **IDLE / WALK / RUN** (blend tree on `Speed`) | ⚠️ **no get-up or hit-reaction clips exist**, which is the bottleneck |
| Root components | `Guard`, `FieldOfView`, `Hearing`, `RotateObject`, `NavMeshAgent`, `CapsuleCollider` (r 0.5, h 2), **`Rigidbody` (non-kinematic, gravity on)**, a disabled `MeshRenderer` | the root Rigidbody **must** be frozen while down, see §5.3 |
| AI | `Guard.Update()` calls `tree.Process()` every frame; strategies drive the `NavMeshAgent` | disabling `Guard` pauses the AI, re-enabling resumes it (`Start()` doesn't run again, the tree is kept) |

---

## 1. The idea in one paragraph

A guard is always in one of three states: **Up** (animated, AI on), **Down** (ragdoll, AI paused) or **GettingUp** (animated again, blending out of the lying pose). `Knockdown()` pauses the AI, the NavMeshAgent, the main capsule and the root Rigidbody, then switches on the same `Ragdoll` component the player uses and pushes it with the kick force. When the hips have been still for a moment, the guard gets up: take a **snapshot** of the lying pose, put the ragdoll back to animated (`Ragdoll.Disable()`, new), move the guard root to where the hips ended up, play a get-up animation, and for ~0.5 s **blend every bone** from the snapshot to the animation, so the body doesn't teleport into the standing pose. When it's done, the agent, colliders and AI come back on.

Nothing reads anything automatically. Every reference is a `[SerializeField]` you drag in the Inspector. The one exception: `GuardKnockdown` collects the bone Transforms *under the Animator you wired*, for the pose snapshot (§5.3 explains why).

---

## 2. UML

### 2.1 Class diagram

```mermaid
classDiagram
    direction LR

    class Ragdoll {
        <<existing, extended>>
        -List~Reparent~ reparentOnDeath
        -List~Transform~ originalParents
        +Transform Hips
        +Rigidbody HipsBody
        +bool IsActive
        +Enable()
        +Disable()
        +SetVelocity(Vector3)
        +AddForce(Vector3, Rigidbody)
    }

    class GuardKnockdown {
        <<new>>
        -Ragdoll ragdoll
        -NavMeshAgent agent
        -Animator animator
        -Rigidbody rootBody
        -List~Behaviour~ pauseWhileDown
        -List~Collider~ disableWhileDown
        -string getUpFaceUpState
        -string getUpFaceDownState
        +bool IsDown
        +Knockdown(Vector3 force, Rigidbody hitBone)
        -DownRoutine() IEnumerator
        -GetUp()
        -RecoverRoutine(string) IEnumerator
        -LateUpdate() pose blend
    }

    class Guard {
        <<existing>>
        -BehaviourTree tree
        +Update() tree.Process()
    }

    class NavMeshAgent {
        <<existing>>
    }

    class Animator {
        <<existing>>
        IDLE / WALK / RUN
        + GetUp_FaceUp (later)
        + GetUp_FaceDown (later)
    }

    GuardKnockdown --> Ragdoll : Enable / Disable / AddForce
    GuardKnockdown --> NavMeshAgent : stop, disable, Warp
    GuardKnockdown --> Guard : pause (enabled = false)
    GuardKnockdown --> Animator : Play(getUp)
```

### 2.2 Sequence: kicked → down → up

```mermaid
sequenceDiagram
    autonumber
    participant K as Kick hit / ContextMenu
    participant GK as GuardKnockdown
    participant AG as NavMeshAgent
    participant RD as Ragdoll
    participant AN as Animator

    K->>GK: Knockdown(force, hitBone)
    GK->>GK: v = agent.velocity (read FIRST)
    GK->>AG: isStopped, enabled = false
    GK->>GK: pause Guard/FOV/Hearing/RotateObject, capsule off, root RB kinematic
    GK->>RD: Enable() + SetVelocity(v) + AddForce(force)
    Note over GK: DownRoutine: wait min time + hips still
    GK->>GK: snapshot every bone's world pose
    GK->>GK: face up or face down? (hips belly axis vs world up)
    GK->>RD: Disable() (kinematic, colliders off, parents restored, animator on)
    GK->>GK: move root under the hips (snapped to NavMesh)
    GK->>AN: Play(getUp state) or nothing (placeholder → IDLE)
    loop LateUpdate, blendTime
        GK->>GK: bones = Slerp(snapshot, animated, w)
    end
    Note over GK: RecoverRoutine: wait for get-up anim to finish
    GK->>AG: enabled, Warp(root), isStopped = false
    GK->>GK: un-pause scripts, capsule on, root RB back
```

### 2.3 Guard states

```mermaid
stateDiagram-v2
    [*] --> Up
    Up: Up (animated, AI on)
    Down: Down (ragdoll, AI paused)
    GettingUp: GettingUp (animated, blending, AI paused)
    Up --> Down : Knockdown()
    Down --> GettingUp : hips still (or max time)
    GettingUp --> Up : blend + get-up anim done
    Down --> Down : kicked again while down (extra push)
```

---

## 3. Work order

Each step ends with something you can see working. Don't start the next step until the current one works.

- [ ] **Step 1 — Ragdoll Builder on the guard + `Ragdoll` component** → §4
  - ✅ test: play `Bazaar_Maz_Guard_Test`. The guard patrols exactly like before. No jitter, nothing stuck.
- [ ] **Step 2 — `Ragdoll.Disable()` + reparent memory** → §5.1
  - ✅ test: it compiles. The player still dies normally with K.
- [ ] **Step 3 — `GuardKnockdown.cs`, only knock down + lie** → §5.2–5.3. Set `maxDownTime` very high for this test.
  - ✅ test: Play → right-click GuardKnockdown → *Debug Knockdown*. The guard falls backwards, lies still and doesn't sink through the floor. Then run *Debug: Find Stuck Bones* on the guard's Ragdoll. It should log nothing, otherwise add the bones it names to the reparent list.
- [ ] **Step 4 — getting up, placeholder** (both get-up state names empty) → §5.3
  - ✅ test: knockdown → after ~2 s the body blends up into IDLE (it looks like levitating, that's expected) → the guard patrols on from where he landed.
- [ ] **Step 5 — real get-up animations** → §6
  - ✅ test: lands on his back → face-up anim; lands on his front → face-down anim. No pop at the start of the blend.
- [ ] **Step 6 — hook up the kick** → §7
- [ ] **Step 7 — tuning** → §8

---

## 4. Step 1 — Ragdoll Builder on the guard

Same as the player (§5.1 of the death note), in **Prefab Mode on `Guard.prefab`**:

1. Make sure the model is in its rest pose (not in Play mode, no Animation window preview).
2. `GameObject → 3D Object → Ragdoll...`. **Don't press Auto-Fill.** The rig is Generic, so it only logs *"Animator or Humanoid Avatar is missing!"*.
3. **Total Mass 70**, Strength 0.
4. Slots (search the Hierarchy for `DEF-`, because the limbs are not under `DEF-spine`):

| Slot | Bone |
|---|---|
| Pelvis | `DEF-spine` |
| Left / Right Hips | `DEF-thigh.L` / `.R` (not `.001`) |
| Left / Right Knee | `DEF-shin.L` / `.R` |
| Left / Right Foot | `DEF-foot.L` / `.R` |
| Left / Right Arm | `DEF-upper_arm.L` / `.R` |
| Left / Right Elbow | `DEF-forearm.L` / `.R` |
| Middle Spine | `DEF-spine.003` |
| Head | `DEF-spine.006` |

5. Check every capsule. They should lie **along** the limb. Fix the bad ones on the bone's Capsule Collider: **Direction Y**, Height = limb length, Center `(0, Height/2, 0)`. Don't rotate bones.
6. Check each limb's **Character Joint → Connected Body** (`DEF-thigh` → `DEF-spine`, `DEF-upper_arm` → `DEF-spine.003`, and so on).
7. All bone objects → layer **`Ragdoll`** (choose **No** for children).
8. Add **`Ragdoll`** to the **model object that has the Animator** (the `ANIMATED_CHAR` instance under the Guard root):
   - `animator` → that Animator
   - `ragBody` → `DEF-spine`
   - `bones` → the 11 Rigidbodies (check there are no duplicates and that `DEF-spine` is in the list)
   - `reparentOnDeath` → **start with the same 11 entries as the player** (ORG-pelvis, ORG-breast, DEF-shoulder, ORG-face, breast, shoulder), if those bones exist on this rig. Then let *Debug: Find Stuck Bones* tell you what's still missing (Step 3).

---

## 5. Code

### 5.1 `Ragdoll.cs`: add `Disable()` (shared with the player)

The player never needs it, but guards have to come back from ragdoll. Three additions:

**a) Next to `Hips`, expose the hips Rigidbody** (`GuardKnockdown` reads its speed):

```csharp
    public Rigidbody HipsBody => ragBody;
```

**b) Remember the original parents.** Add a field:

```csharp
    // Where each reparented bone lived before Enable(), so Disable() can put it back.
    private readonly List<Transform> originalParents = new();
```

and change the reparent loop in `Enable()` to:

```csharp
        originalParents.Clear();
        foreach (Reparent r in reparentOnDeath)
        {
            originalParents.Add(r.bone != null ? r.bone.parent : null);
            if (r.bone != null && r.newParent != null)
                r.bone.SetParent(r.newParent, true);
        }
```

**c) The new method:**

```csharp
    // Physical -> animated again. Used by guards getting back up.
    public void Disable()
    {
        if (!IsActive)
            return;

        SetPhysics(false); // kinematic + colliders off first, so nothing gets flung

        for (int i = 0; i < reparentOnDeath.Count && i < originalParents.Count; i++)
        {
            Transform bone = reparentOnDeath[i].bone;
            if (bone != null && originalParents[i] != null)
                bone.SetParent(originalParents[i], true);
        }

        if (animator != null)
            animator.enabled = true;

        IsActive = false;
    }
```

**How it works**
- **Order matters.** Bones go kinematic *before* the parents change. A non-kinematic Rigidbody that gets reparented is teleported by physics.
- **`SetParent(..., true)`** keeps the world pose, so nothing jumps visually. The Animator then overwrites everything on the next frame anyway, and that's what the blend in §5.3 hides.
- `originalParents` is filled **at the moment of `Enable()`**, not in `Awake`, so it's always correct even if the hierarchy changed.

### 5.2 Inspector: `GuardKnockdown` on the Guard root

- `ragdoll` → the Ragdoll on the model
- `agent` → the NavMeshAgent
- `animator` → the model's Animator (the same one `NPC.animator` uses)
- `rootBody` → the **root's** Rigidbody (not a bone!)
- `pauseWhileDown` → `Guard`, `FieldOfView`, `Hearing`, `RotateObject`
- `disableWhileDown` → the root's Capsule Collider
- leave both get-up state names **empty** until §6

**Do NOT add:** `GuardKnockdown` itself, `Ragdoll`, or the Animator.

### 5.3 `GuardKnockdown.cs`

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Knocks a guard down into a ragdoll, waits until the body lies still,
// then blends back into animation and resumes the AI.
public class GuardKnockdown : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Ragdoll ragdoll;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Animator animator;
    [Tooltip("The guard root's own Rigidbody, NOT a ragdoll bone. Frozen while down.")]
    [SerializeField] private Rigidbody rootBody;
    [Tooltip("Guard, FieldOfView, Hearing, RotateObject")]
    [SerializeField] private List<Behaviour> pauseWhileDown = new();
    [Tooltip("The guard's main capsule collider.")]
    [SerializeField] private List<Collider> disableWhileDown = new();

    [Header("Lying down")]
    [SerializeField] private float minDownTime = 1.5f;
    [SerializeField] private float maxDownTime = 5f;
    [Tooltip("Hips slower than this (m/s) count as lying still.")]
    [SerializeField] private float settleSpeed = 0.2f;
    [Tooltip("How long the hips must stay still before getting up.")]
    [SerializeField] private float settleTime = 0.3f;

    [Header("Getting up")]
    [Tooltip("Seconds to blend from the lying pose into the animation.")]
    [SerializeField] private float blendTime = 0.5f;
    [Tooltip("Animator state for getting up from the back. Empty = blend straight into locomotion.")]
    [SerializeField] private string getUpFaceUpState = "";
    [Tooltip("Animator state for getting up from the belly. Empty = blend straight into locomotion.")]
    [SerializeField] private string getUpFaceDownState = "";
    [Tooltip("Local axis of the hips bone that points OUT OF THE BELLY. Find it with Debug: Face Up Or Down.")]
    [SerializeField] private Vector3 hipsBellyAxis = Vector3.forward;
    [Tooltip("Turn the guard 180° after getting up from the back (depends on the animation).")]
    [SerializeField] private bool faceUpFlipYaw = true;
    [SerializeField] private bool faceDownFlipYaw = false;

    [Header("Debug")]
    [SerializeField] private float debugForce = 300f;

    public bool IsDown { get; private set; }

    // Pose blend data. bones[0] is the Animator object itself and is skipped.
    private Transform[] bones;
    private Quaternion[] snapRot;
    private Quaternion[] animRot;
    private Vector3 snapHipsPos;
    private float blendWeight = 1f; // 1 = fully animated, no blending
    private bool rootWasKinematic;

    private void Awake()
    {
        bones = animator.GetComponentsInChildren<Transform>(true);
        snapRot = new Quaternion[bones.Length];
        animRot = new Quaternion[bones.Length];
    }

    // Call this from whatever hits the guard. hitBone = null -> force goes on the hips.
    public void Knockdown(Vector3 force, Rigidbody hitBone = null)
    {
        if (IsDown)
        {
            // Kicked while lying: just push the body some more.
            if (ragdoll.IsActive)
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

        foreach (Behaviour b in pauseWhileDown)
            if (b != null) b.enabled = false;
        foreach (Collider c in disableWhileDown)
            if (c != null) c.enabled = false;

        // 3. Freeze the root's own Rigidbody, or it falls through the floor without its capsule.
        if (rootBody != null)
        {
            rootWasKinematic = rootBody.isKinematic;
            rootBody.linearVelocity = Vector3.zero;
            rootBody.isKinematic = true;
        }

        // 4. Go limp, keep momentum, apply the hit.
        blendWeight = 1f;
        ragdoll.Enable();
        ragdoll.SetVelocity(velocity);
        ragdoll.AddForce(force, hitBone);

        StopAllCoroutines();
        StartCoroutine(DownRoutine());
    }

    private IEnumerator DownRoutine()
    {
        float t = 0f;
        float stillFor = 0f;

        while (t < maxDownTime)
        {
            t += Time.deltaTime;
            stillFor = ragdoll.HipsBody.linearVelocity.magnitude < settleSpeed ? stillFor + Time.deltaTime : 0f;

            if (t >= minDownTime && stillFor >= settleTime)
                break;
            yield return null;
        }

        GetUp();
    }

    private void GetUp()
    {
        Transform hips = ragdoll.Hips;

        // 1. Snapshot the lying pose in world space, BEFORE anything moves.
        for (int i = 1; i < bones.Length; i++)
            snapRot[i] = bones[i].rotation;
        snapHipsPos = hips.position;

        bool faceUp = Vector3.Dot(hips.TransformDirection(hipsBellyAxis), Vector3.up) > 0f;

        // Direction the body is lying in: from hips to head, flattened.
        Vector3 bodyDir = Vector3.ProjectOnPlane(hips.up, Vector3.up); // Rigify bones point along local Y
        if (bodyDir.sqrMagnitude < 0.001f)
            bodyDir = transform.forward;
        if (faceUp ? faceUpFlipYaw : faceDownFlipYaw)
            bodyDir = -bodyDir;

        // 2. Back to animated. Bones go kinematic and parents are restored.
        ragdoll.Disable();

        // 3. Move the guard root under the hips, onto the NavMesh. The bones move along,
        //    but the snapshot still holds the lying pose, so the blend starts from there.
        Vector3 target = snapHipsPos;
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            target = hit.position;
        transform.SetPositionAndRotation(target, Quaternion.LookRotation(bodyDir.normalized, Vector3.up));

        // 4. Start the animation and the blend.
        string state = faceUp ? getUpFaceUpState : getUpFaceDownState;
        if (!string.IsNullOrEmpty(state))
            animator.Play(state, 0, 0f);

        blendWeight = 0f;
        StartCoroutine(RecoverRoutine(state));
    }

    // Runs after the Animator has posed the bones this frame.
    private void LateUpdate()
    {
        if (blendWeight >= 1f)
            return;

        blendWeight = Mathf.MoveTowards(blendWeight, 1f, Time.deltaTime / blendTime);

        // Read ALL animated rotations first: setting a parent's rotation
        // changes its children's world rotation, so reading and writing must be separate passes.
        for (int i = 1; i < bones.Length; i++)
            animRot[i] = bones[i].rotation;
        Vector3 animHipsPos = ragdoll.Hips.position;

        for (int i = 1; i < bones.Length; i++)
            bones[i].rotation = Quaternion.Slerp(snapRot[i], animRot[i], blendWeight);
        ragdoll.Hips.position = Vector3.Lerp(snapHipsPos, animHipsPos, blendWeight);
    }

    private IEnumerator RecoverRoutine(string state)
    {
        // Wait for the blend.
        while (blendWeight < 1f)
            yield return null;

        // Wait for the get-up animation, if there is one.
        if (!string.IsNullOrEmpty(state))
        {
            while (animator.GetCurrentAnimatorStateInfo(0).IsName(state)
                   && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
                yield return null;
        }

        // Back to normal.
        if (rootBody != null)
            rootBody.isKinematic = rootWasKinematic;
        foreach (Collider c in disableWhileDown)
            if (c != null) c.enabled = true;

        agent.enabled = true;
        if (agent.isOnNavMesh)
        {
            agent.Warp(transform.position);
            agent.isStopped = false;
        }

        foreach (Behaviour b in pauseWhileDown)
            if (b != null) b.enabled = true;

        IsDown = false;
    }

    [ContextMenu("Debug Knockdown (push backwards)")]
    private void DebugKnockdown()
    {
        Knockdown(-transform.forward * debugForce + Vector3.up * debugForce * 0.3f);
    }

    [ContextMenu("Debug: Face Up Or Down")]
    private void DebugFaceUpOrDown()
    {
        float dot = Vector3.Dot(ragdoll.Hips.TransformDirection(hipsBellyAxis), Vector3.up);
        Debug.Log($"{name}: belly axis dot up = {dot:F2} → {(dot > 0f ? "FACE UP" : "FACE DOWN")}", this);
    }
}
```

### 5.4 How it works

- **Same structure as `PlayerDeath`, but with a way back.** Everything `Knockdown()` switches off, `RecoverRoutine()` switches on again, in reverse order.
- **The root Rigidbody.** Your guard root has a non-kinematic Rigidbody with gravity. With the capsule off, it would fall through the floor and pull the whole model down with it. So it goes kinematic while down, and gets its **original** setting back afterwards (`rootWasKinematic`).
- **"Lying still" = hips slower than `settleSpeed` for `settleTime` seconds**, after at least `minDownTime`. `maxDownTime` makes sure a body stuck on a slope or jittering still gets up.
- **Why a pose snapshot and blend.** The moment the Animator turns back on, it snaps every bone to frame 1 of the animation. Without the blend, the guard would teleport from lying to standing in one frame. The snapshot remembers each bone's lying rotation, and `LateUpdate` (which runs *after* the Animator) mixes from that toward whatever the Animator wants, from 0 → 1 over `blendTime`.
- **Why `GetComponentsInChildren` on the Animator here**, when we don't do auto-wiring: this isn't wiring. It's every bone under the Animator *you dragged in*, used only to copy a pose. The face and finger bones are included too, and that's fine: blending them costs a few hundred quaternion lerps per frame, only while getting up.
- **Two passes in `LateUpdate`.** Setting a parent's world rotation changes the children's world rotation. So first read *all* the animated rotations, then write *all* the blended ones.
- **Moving the root.** While lying, the guard root (and the NavMeshAgent) is still where the kick hit him, and the body is a few metres away. Before standing up, the root moves to the hips (snapped onto the NavMesh), so he gets up where he landed and the agent continues from there.
- **`agent.Warp()`** places the agent at the new spot without trying to path there.
- **Kicked again while down** → just more force on the body. The timer starts over only when he's up again.

---

## 6. Step 5 — get-up animations (needed before it looks good)

`ANIMATED_CHAR` only has IDLE / WALK / RUN. **Two new clips are needed**: getting up from the back and getting up from the belly, about 1.5–3 s each.

Where from:
- **Animate them in Blender on the same Rigify rig** (whoever animates the NPCs). This is the safest option: same rig, same export, the clips work straight away as Generic.
- ❌ **Mixamo / Asset Store clips won't work directly.** They're Humanoid clips, and the guard is Generic. Switching the guard to Humanoid is possible (map the `DEF-` bones in the Avatar), but then IDLE/WALK/RUN would need re-importing too. That's a bigger decision, not part of this week.

Animator setup (`Guard_animation_controller`):
1. Add the two states, e.g. **`GetUp_FaceUp`** and **`GetUp_FaceDown`**, with the clips in them. No transitions *into* them; the code calls `Play()`.
2. From each, a transition **→ Locomotion** with **Has Exit Time = 1**, transition about 0.2 s.
3. **Apply Root Motion: off.** The clips should get up **in place**. If they move forward a lot, the guard slides back at the end.
4. Type the state names into `getUpFaceUpState` / `getUpFaceDownState`.

Find the belly axis (once):
1. Debug Knockdown, then let him lie **on his back**, with `maxDownTime` set high for this test.
2. Right-click → **Debug: Face Up Or Down**. It should say FACE UP.
3. If it says FACE DOWN, try `hipsBellyAxis` = `(0,0,-1)`, then `(1,0,0)` / `(-1,0,0)`, until back = UP and belly = DOWN.
4. Then set `faceUpFlipYaw` / `faceDownFlipYaw` by eye: if he gets up and the body suddenly spins 180° at the start, flip that one.

---

## 7. Step 6 — hooking up the kick

When the `Kicking` state does its hit check (a sphere cast or overlap in front of the player):

```csharp
GuardKnockdown guard = hit.collider.GetComponentInParent<GuardKnockdown>();
if (guard != null)
    guard.Knockdown(transform.forward * kickForce + Vector3.up * kickLift, hit.rigidbody);
```

- A standing guard → `hit.collider` is the root capsule, `hit.rigidbody` is the **root** Rigidbody. That isn't a bone, so pass `null` in that case: `hit.rigidbody != null && hit.rigidbody != guardRoot ? ... : null`, or just pass `null` for v1.
- A lying guard → the hit lands on a bone collider (Ragdoll layer), `GetComponentInParent` still finds `GuardKnockdown`, and that bone gets the push.
- The kick's sphere cast must include the **Ragdoll** layer to hit lying guards, and the guard's own layer (11) to hit standing ones.
- `Vector3.up * kickLift` lifts the guard off the ground instead of sliding him along it.

---

## 8. Tuning & known gotchas

| Problem | Cause | Fix |
|---|---|---|
| Guard sinks through the floor when knocked down | root Rigidbody still dynamic | wire `rootBody` (§5.2) |
| Part of the body stretches up into the air | Rigify bone under a frozen control bone | Ragdoll → *Debug: Find Stuck Bones*, add what it lists to `reparentOnDeath` |
| Pops into the standing pose with no blend | `blendTime` 0, or `LateUpdate` not running | check `blendTime` ≈ 0.4–0.6 |
| Twists 180° when getting up | yaw flip wrong for this animation | toggle `faceUpFlipYaw` / `faceDownFlipYaw` |
| Gets up and then slides back | get-up clip has root motion | make the clip in place, Apply Root Motion off |
| Gets up and just stands there | patrol strategy didn't re-send a destination after `Warp` | add `public void ResetAI() => tree.Reset();` to `Guard` and call it at the end of `RecoverRoutine` (`Node.Reset()` exists, and `Leaf` passes it on to its strategy) |
| Guard gets up inside a wall | hips ended up off the NavMesh | `NavMesh.SamplePosition` radius 2 → 3–4 |
| Player walks through lying guards | `Ragdoll` × player layer off in the collision matrix | turn it on, so lying guards block you (the player's own ragdoll colliders are off while alive, so this is safe) |
| Gets up while still sliding down a slope | `maxDownTime` hit | raise `maxDownTime`, or lower `settleSpeed` a bit |
| Animation window error spam about missing curves after reparent | reparented bones restored to the wrong parent | check `Disable()` runs, and that `reparentOnDeath` entries aren't null |

---

## 9. Later 

- **Small hits = stumble only** (option A): a hit-reaction clip + `agent.Move(-forward * 0.5f)` + AI paused ~0.8 s, no ragdoll. Light kicks stumble, strong kicks knock down.
- **Guard reacts after getting up:** set him to `Alert` and chase the player who kicked him.
- **Active ragdoll** (wobble/catch with physics): `ConfigurableJoint` slerp drives toward the animated pose, building on the same `Ragdoll`. 1–3 weeks.
