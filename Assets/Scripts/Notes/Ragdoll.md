# Death Ragdoll & Death Camera.

Project: Aavikkorotta
Status: **planned**, start 2026-11-04. None of these scripts are in the project yet. Add them by hand.
Scope: the player dies → body goes ragdoll and keeps its momentum, and a cinematic third-person camera with slow motion takes over. Guards get a ragdoll death too, using the same `Ragdoll` component.
Not in scope: an *active* ragdoll (balancing, stagger and recover). That's a separate 1–3 week job for later.
Related: [[Player movement and look - dev note]] · [[Vault and mantle - dev note]] · [[Ledge hang and climb - dev note]]

Estimate: **~1 week total**
- Player ragdoll + `PlayerDeath` + `DeathCamera`: 2–4 days
- Guard ragdoll death: 1–2 days, faster because the bone setup is learned on the player first
- Tuning and bugs: ~1 day

---

## 1. The idea in one paragraph

While alive, the ragdoll **exists but does nothing**: every bone Rigidbody is kinematic and every bone collider is off, so the Animator moves the bones and the `CharacterController` never collides with its own body. On death, a single event (`PlayerDied`) fires. `PlayerDeath` switches off every gameplay script and the `CharacterController`, turns bone physics on, and copies the player's last velocity into every bone so the body keeps tumbling the way you were running. `DeathCamera` hears the same event, takes over the Cinemachine priority, frames the hips, and plays a short slow motion. Guards use the same `Ragdoll` component through `GuardDeath`.

Nothing reads anything automatically. Every reference is a `[SerializeField]` you drag in the Inspector.

---

## 2. UML

### 2.1 Class diagram

`<<existing>>` = already in the project. `<<new>>` = script from this note. `<<asset>>` = ScriptableObject asset you create in the editor.

```mermaid
classDiagram
    direction LR

    class Ragdoll {
        <<new>>
        -Animator animator
        -Rigidbody hipsBody
        -List~Rigidbody~ bones
        -int solverIterations
        -int solverVelocityIterations
        -List~Collider~ boneColliders
        +Transform Hips
        +bool IsActive
        +Enable()
        +SetVelocity(Vector3 velocity)
        +AddForce(Vector3 force, Rigidbody bone)
        -SetPhysics(bool on)
    }

    class PlayerDeath {
        <<new>>
        -Ragdoll ragdoll
        -CharacterController characterController
        -List~Behaviour~ disableOnDeath
        -List~Renderer~ showOnDeath
        -bool debugKillKey
        +bool IsDead
        -Die()
    }

    class DeathCamera {
        <<new>>
        -Ragdoll playerRagdoll
        -int livePriority
        -int deathPriority
        -float slowMoScale
        -float slowMoDuration
        -float returnDuration
        -OnPlayerDied()
        -SlowMotion() IEnumerator
        -SetTimeScale(float scale)
    }

    class KillZone {
        <<new>>
        -string playerTag
        -OnTriggerEnter(Collider other)
    }

    class GuardDeath {
        <<new>>
        -Ragdoll ragdoll
        -NavMeshAgent agent
        -List~Behaviour~ disableOnDeath
        -List~Collider~ disableCollidersOnDeath
        -float debugKillForce
        +bool IsDead
        +Die(Vector3 hitForce, Rigidbody hitBone)
    }

    class VoidEventChannelSO {
        <<asset>>
        PlayerDied
        +RaiseEvent()
        +OnEventRaised
    }

    class PlayerStateEventChannelSO {
        <<existing>>
        +RaiseEvent(EPlayerState)
    }

    class PlayerState {
        <<existing>>
        +EPlayerState CurrentPlayerState
    }

    class InputController {
        <<existing>>
        -UpdateControls(EPlayerState)
    }

    class CinemachineCamera {
        <<existing>>
        +Priority
        +Follow
        +LookAt
    }

    KillZone ..> VoidEventChannelSO : raises
    PlayerDeath ..> VoidEventChannelSO : listens + raises on debug key
    DeathCamera ..> VoidEventChannelSO : listens

    PlayerDeath --> Ragdoll : Enable() + SetVelocity()
    DeathCamera --> Ragdoll : follows Hips
    DeathCamera --> CinemachineCamera : sets Priority/Follow
    GuardDeath --> Ragdoll : Enable() + AddForce()

    PlayerDeath ..> PlayerStateEventChannelSO : raises Dead
    PlayerStateEventChannelSO ..> PlayerState : sets state
    PlayerState ..> InputController : broadcasts state
```

### 2.2 Sequence: player dies

```mermaid
sequenceDiagram
    autonumber
    participant KZ as KillZone / debug key
    participant EV as PlayerDied (VoidEventChannelSO)
    participant PD as PlayerDeath
    participant PS as PlayerState
    participant IC as InputController
    participant RD as Ragdoll
    participant DC as DeathCamera
    participant CM as Cinemachine Brain

    KZ->>EV: RaiseEvent()
    EV->>PD: Die()
    PD->>PD: v = characterController.velocity (read FIRST)
    PD->>PS: changePlayerStateEvent(Dead)
    PS->>IC: onPlayerStateChanged(Dead)
    IC->>IC: inputs.Player.Disable()
    PD->>PD: disable scripts in list + CharacterController
    PD->>RD: Enable()
    RD->>RD: animator off, bones non-kinematic, colliders on
    PD->>RD: SetVelocity(v)
    EV->>DC: OnPlayerDied()
    DC->>DC: Follow/LookAt = ragdoll.Hips
    DC->>CM: Priority 20 (beats normal/roll cam at 10)
    DC->>DC: slow-mo 0.3x for 1.2s real time, ease back to 1x
```

Subscribers run in subscription order, so `PlayerDeath` and `DeathCamera` may run either way around. That's fine. Neither depends on the other having already run.

### 2.3 Sequence: guard dies

```mermaid
sequenceDiagram
    autonumber
    participant K as Kick hit (later) / ContextMenu
    participant GD as GuardDeath
    participant AG as NavMeshAgent
    participant RD as Ragdoll

    K->>GD: Die(hitForce, hitBone)
    GD->>GD: v = agent.velocity
    GD->>AG: isStopped = true, enabled = false
    GD->>GD: disable Guard, FieldOfView, Hearing + main capsule collider
    GD->>RD: Enable()
    GD->>RD: SetVelocity(v)
    GD->>RD: AddForce(hitForce, hitBone or hips)
```

### 2.4 Bone states

```mermaid
stateDiagram-v2
    [*] --> Animated
    Animated: Animated (alive)
    Animated: Animator ON
    Animated: bones kinematic
    Animated: bone colliders OFF
    Physical: Physical (dead)
    Physical: Animator OFF
    Physical: bones simulated
    Physical: bone colliders ON
    Animated --> Physical : Ragdoll.Enable()
    Physical --> [*] : scene reload / respawn (later)
```

---

## 3. Work order for tomorrow

Each step ends with something you can see working. Don't start the next step until the current one works.

- [ ] **Step 0 — enum + event asset** (10 min) → §4
- [ ] **Step 1 — Ragdoll Wizard on the player body + `Ragdoll.cs`** (½–1 day) → §5
  - ✅ test: play, run around. Nothing should feel different. No jitter and no getting stuck on your own body.
- [ ] **Step 2 — `PlayerDeath.cs` + debug key K** (½ day) → §6
  - ✅ test: run and press K. The body should fly forward and tumble instead of dropping straight down.
- [ ] **Step 3 — `DeathCamera.cs` + Cinemachine setup** (½–1 day) → §7
  - ✅ test: press K. The camera cuts or blends to third person on the body, with slow motion that eases back to normal.
- [ ] **Step 4 — `KillZone.cs`** (1 h) → §8
  - ✅ test: walk or fall into a trigger box and you die.
- [ ] ~~**Step 5 — guard ragdoll + `GuardDeath.cs`**~~ → replaced: guards are staggered, not killed. See [[Guard ragdoll and stagger - dev note]]
  - ✅ test: right-click the component → *Debug Kill*. The guard falls backwards.
- [ ] **Step 6 — tuning pass** → §10

---

## 4. Step 0 — edits to existing code + assets

### 4.1 `PlayerState.cs`: add `Dead` at the **end**

```csharp
public enum EPlayerState
{
    None = 0,
    Idle = 1,
    // ... unchanged ...
    Kicking = 11,
    Rolling = 12,
    Dead = 13,      // NEW — always append, never insert
}
```

**Why at the end:** Unity saves enum fields as **numbers** in scenes and prefabs. Inserting `Dead` in the middle would shift every value after it, and every saved `Rolling` would quietly turn into something else.

### 4.2 `InputController.cs`: turn input off when dead

In `UpdateControls(EPlayerState playerState)`, add one more branch:

```csharp
else if (playerState == EPlayerState.Dead)
{
    inputs.Player.Disable();
}
```

**Why:** input callbacks (`OnJump` etc.) still fire on **disabled** MonoBehaviours, because `enabled = false` only stops Unity messages like `Update`. Disabling the action map is the only reliable way to make dead input do nothing.

⚠️ **Pause gotcha:** `ToggleInputs(false)` (unpause) calls `inputs.Player.Enable()`, which would turn input back on after death. Fix: remember the last state in `UpdateControls` (`lastState = playerState;`) and in `ToggleInputs` only re-enable `if (lastState != EPlayerState.Dead)`. The other option is to block the pause menu entirely while dead (see §10).

### 4.3 Assetsd

- `Create → Events → Void Event Channel` → name it **`PlayerDied`**. Put it next to the other event channel assets.
- **Layer:** `Project Settings → Tags and Layers` → add a layer **`Ragdoll`**.
- **Collision matrix:** `Project Settings → Physics → Layer Collision Matrix`. `Ragdoll` vs `Ragdoll` should stay **on**, because limbs need to hit each other or arms pass through the torso. `Ragdoll` vs the player's own layer can be off.
- **Parkour raycasts:** make sure `Ragdoll` is **not** in the LayerMasks of `ParkourScanner`, `LedgeDetector`, `VaultV2`, `walkableLayers`, etc. The colliders are off while alive anyway, so this only matters for a dead guard's body lying in the street.

---

## 5. Step 1 — Ragdoll Wizard + `Ragdoll.cs`

### 5.1 Editor: build the ragdoll (player body)

The character FBXs are **Generic** rigs, not Humanoid, so the wizard can't fill the bones in for you. That takes about 30 minutes by hand.

1. Open the player prefab. Find the body model under it, the one `AnimationConroller`'s Animator drives.
2. `GameObject → 3D Object → Ragdoll...`
3. Drag the bones into the slots:

| Wizard slot | Means | Typical Generic bone name |
|---|---|---|
| Pelvis | root of the ragdoll | `Hips` / `pelvis` |
| Left Hips | **left upper leg** (thigh), not the pelvis! | `LeftUpLeg` / `thigh.L` |
| Left Knee | left lower leg | `LeftLeg` / `shin.L` |
| Left Foot | left foot | `LeftFoot` |
| Right Hips / Knee / Foot | same, right side | |
| Left Arm | left **upper** arm | `LeftArm` / `upper_arm.L` |
| Left Elbow | left forearm | `LeftForeArm` |
| Right Arm / Elbow | same, right side | |
| Middle Spine | a spine bone ~chest height | `Spine1` / `Spine2` |
| Head | head | `Head` |

4. **Total Mass: 60.** The wizard default of 20 makes the body feel like paper.
5. Press Create. Then **select every new collider and check the green gizmos** in Scene view. Capsules should roughly cover each limb. A capsule pointing sideways means a wrong bone in a slot, or try *Flip Forward*.
6. Put all the bone objects on the **`Ragdoll`** layer. When Unity asks *"change children too?"*, choose **No**, or the mesh moves layers as well.
7. Add a **`Ragdoll`** component to the body object (the Animator object), then drag in:
   - `animator` → the body's Animator
   - `hipsBody` → the Pelvis Rigidbody
   - `bones` → **all 11** Rigidbodies the wizard made (pelvis, 2× upper leg, 2× lower leg, spine, head, 2× upper arm, 2× forearm). The feet get no Rigidbody from the wizard; they ride on the lower leg.

### 5.2 `Ragdoll.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

// Holds one character's ragdoll and switches it between
// "animated" (alive) and "physical" (dead).
// Shared by the player and guards.
public class Ragdoll : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody hipsBody;
    [Tooltip("Every Rigidbody the Ragdoll Wizard created. Drag them in by hand.")]
    [SerializeField] private List<Rigidbody> bones = new();

    [Header("Stability")]
    [Tooltip("Higher = joints stretch less at high speed. Unity default is 6.")]
    [SerializeField] private int solverIterations = 12;
    [Tooltip("Higher = less jitter/bounce on landing. Unity default is 1.")]
    [SerializeField] private int solverVelocityIterations = 4;

    // Colliders that live on the same objects as the bones (the wizard puts them there).
    private readonly List<Collider> boneColliders = new();

    public Transform Hips => hipsBody.transform;
    public bool IsActive { get; private set; }

    private void Awake()
    {
        foreach (Rigidbody rb in bones)
        {
            boneColliders.AddRange(rb.GetComponents<Collider>());
            rb.solverIterations = solverIterations;
            rb.solverVelocityIterations = solverVelocityIterations;
        }

        SetPhysics(false); // start alive: animated, no collisions
    }

    // Alive -> dead. Safe to call twice.
    public void Enable()
    {
        if (IsActive)
            return;

        if (animator != null)
            animator.enabled = false; // otherwise it keeps overwriting the bones every frame

        SetPhysics(true);
        IsActive = true;
    }

    // Gives every bone the same velocity, so the body carries the
    // character's momentum instead of dropping straight down.
    public void SetVelocity(Vector3 velocity)
    {
        foreach (Rigidbody rb in bones)
            rb.linearVelocity = velocity;
    }

    // An impulse on one bone (e.g. the one a kick hit), or on the hips if none given.
    public void AddForce(Vector3 force, Rigidbody bone = null)
    {
        Rigidbody target = bone != null ? bone : hipsBody;
        target.AddForce(force, ForceMode.Impulse);
    }

    private void SetPhysics(bool on)
    {
        foreach (Rigidbody rb in bones)
        {
            rb.isKinematic = !on;
            rb.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            rb.collisionDetectionMode = on
                ? CollisionDetectionMode.ContinuousSpeculative
                : CollisionDetectionMode.Discrete;
        }

        foreach (Collider col in boneColliders)
            col.enabled = on;
    }
}
```

### 5.3 How it works

- **`bones` is a list you fill by hand.** It isn't found automatically, so you can see exactly what's part of the ragdoll, and stray Rigidbodies elsewhere in the hierarchy (props, the zipline sphere) never get grabbed by mistake.
- **`Awake` collects the colliders sitting on those same bones.** This only reads objects already in your list, so it's not auto-wiring. It saves dragging 11 colliders in as well.
- **`SetPhysics(false)` while alive does two things:**
  - *kinematic* → physics doesn't move the bones, so the Animator is in control
  - *colliders off* → the `CharacterController` capsule can't bump into its own arms and legs. Without this you'd get stuck on yourself or jitter during parkour.
- **`Enable()` turns the Animator off first.** An enabled Animator writes bone rotations every frame and would fight the physics, so the body would freeze in its last pose and slide.
- **`linearVelocity`** is the Unity 6 name. `velocity` is obsolete in 6000.x and gives a warning.
- **Interpolation on when dead** stops the body visibly stuttering during slow motion, when physics steps are further apart than render frames.
- **`ContinuousSpeculative`** stops a fast-flying limb from passing through thin walls. It's only set when dead; on kinematic bodies Discrete is cheaper and enough.
- **Solver iterations 12/4** keep joints from stretching like rubber when you die at full sprint (`maxRunSpeed` 9 m/s).

---

## 6. Step 2 — `PlayerDeath.cs`

Put it on the **player root** (the object with `CharacterController` and `PlayerState`).

### 6.1 Script

```csharp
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

    private void Die()
    {
        if (IsDead)
            return;
        IsDead = true;

        // 1. Read velocity BEFORE disabling the controller. A disabled CC reports zero.
        Vector3 deathVelocity = characterController.velocity;

        // 2. Tell everyone via the existing state system (InputController turns input off).
        changePlayerStateEvent.RaiseEvent(EPlayerState.Dead);

        // 3. Stop all gameplay scripts.
        foreach (Behaviour b in disableOnDeath)
            if (b != null)
                b.enabled = false;

        // CharacterController is a Collider, not a Behaviour, so it has its own line.
        characterController.enabled = false;

        // 4. Show parts that were hidden in first person.
        foreach (Renderer r in showOnDeath)
            if (r != null)
                r.shadowCastingMode = ShadowCastingMode.On;

        // 5. Go limp and keep the momentum.
        ragdoll.Enable();
        ragdoll.SetVelocity(deathVelocity);
    }
}
```

### 6.2 How it works

- **One event, many listeners.** `PlayerDeath` doesn't know about `DeathCamera` or `KillZone`. They're only connected through the `PlayerDied` asset, the same pattern as every other event channel in the project.
- **The order inside `Die()` matters:**
  1. velocity first, because once the CC is disabled `velocity` is zero
  2. state `Dead` next, so `InputController` disables input before anything else can react to a key press
  3. then scripts, the CC, renderers and the ragdoll
- **`disableOnDeath` is a list of `Behaviour`** (the base class of every MonoBehaviour, Animator, etc.), so any component can be dragged in.
- **`IsDead` guard:** a kill zone plus a guard catching you in the same frame would otherwise run `Die()` twice.
- **Debug key** only exists in the editor and development builds, so it can't ship.
- **`showOnDeath`:** FPS bodies often have the head set to *Shadows Only* so it doesn't block the camera. The death camera looks at the body from outside, so switch those back to *On*. Leave the list empty if the body is fully visible already.

### 6.3 Inspector: what goes in `disableOnDeath`

Drag in the ones that are on your player (go through the Inspector top to bottom):

- [ ] `PlayerController`
- [ ] `PlayerLook`
- [ ] `InputController`, after `Dead` has already disabled the action map. This also stops its event subscriptions.
- [ ] `RotateBodyToMoveDir`
- [ ] `CameraLockHead`: otherwise it keeps calling `LookAt` on the neck and fights the ragdoll
- [ ] `AnimationConroller`: it calls `animator.Play(...)` on state events
- [ ] `ParkourScanner`, `Slide`, `WallRun`, `Climb`, `ClimbV2`
- [ ] `LedgeDetector`, `LedgeClimb`, `Vault` / `VaultV2`
- [ ] `ZiplineDetector` (if on the player)
- [ ] `CameraSettings` (on the FPS camera; stops crouch/dutch tilt logic)
- [ ] Footstep scripts (`FootstepFoot`), or footsteps will play when the ragdoll's feet hit things

**Do NOT add:** `PlayerState` (it has to stay subscribed to receive `Dead`), `PlayerDeath` itself, or `Ragdoll`.

---

## 7. Step 3 — `DeathCamera.cs` + Cinemachine

### 7.1 Editor: create the camera

1. In the scene (not inside the player prefab): `GameObject → Cinemachine → Cinemachine Camera`. Name it **`DeathCam`**.
2. **Position Control → `Follow`**, then:
   - **Binding Mode: `World Space`.** ⚠️ Very important: the hips spin wildly while tumbling. Any binding mode that follows the target's rotation will throw the camera around with them.
   - Follow Offset e.g. `(0, 2.5, -4)`, which is behind and above
   - Damping ~`1` on each axis for a smooth, floaty follow
3. **Rotation Control → `Rotation Composer`.** Damping ~`0.5`, keeps the body framed.
4. **Add Extension → `Cinemachine Deoccluder`**, so the camera pulls in instead of going inside a wall. Set its collide-against mask to world geometry, **not** `Ragdoll`.
5. Lens: Field of View a bit narrower than gameplay, e.g. 50, for a more cinematic look.
6. Add the **`DeathCamera`** component and drag the **player's `Ragdoll`** into `playerRagdoll`.
7. **Blend:** on the Main Camera's `CinemachineBrain` → Custom Blends → add **`normalCamera` → `DeathCam`**:
   - **Cut** is the safest: the FPS camera may follow the head bone, which is already flailing, so a long blend starts from a spinning view
   - or **Ease Out, 0.3 s** if a Cut feels too harsh
   - add **`rollCamera` → `DeathCam`** too, for deaths during a roll

### 7.2 Script

```csharp
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

// Third-person death camera: takes over Cinemachine priority when the
// player dies, frames the ragdoll's hips, plays a short slow motion.
[RequireComponent(typeof(CinemachineCamera))]
public class DeathCamera : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Ragdoll playerRagdoll;

    [Header("Priority")]
    [Tooltip("While alive. Below normalCamera/rollCamera (they use 10 / -10).")]
    [SerializeField] private int livePriority = -10;
    [Tooltip("On death. Must beat 10.")]
    [SerializeField] private int deathPriority = 20;

    [Header("Slow motion")]
    [SerializeField, Range(0.05f, 1f)] private float slowMoScale = 0.3f;
    [Tooltip("Real-time seconds held at slow-mo before easing back.")]
    [SerializeField] private float slowMoDuration = 1.2f;
    [Tooltip("Real-time seconds to ease back to normal speed.")]
    [SerializeField] private float returnDuration = 0.5f;

    [Header("Listening to Events")]
    [SerializeField] private VoidEventChannelSO playerDiedEvent;

    private CinemachineCamera cam;
    private float defaultFixedDeltaTime;

    private void Awake()
    {
        cam = GetComponent<CinemachineCamera>();
        defaultFixedDeltaTime = Time.fixedDeltaTime;
        cam.Priority = livePriority;
    }

    private void OnEnable()
    {
        playerDiedEvent.OnEventRaised += OnPlayerDied;
    }

    private void OnDisable()
    {
        playerDiedEvent.OnEventRaised -= OnPlayerDied;
        SetTimeScale(1f); // never leave the game stuck in slow-mo
    }

    private void OnPlayerDied()
    {
        cam.Follow = playerRagdoll.Hips;
        cam.LookAt = playerRagdoll.Hips;
        cam.Priority = deathPriority;

        StopAllCoroutines();
        StartCoroutine(SlowMotion());
    }

    private IEnumerator SlowMotion()
    {
        SetTimeScale(slowMoScale);

        // Realtime: WaitForSeconds would itself be slowed down by timeScale.
        yield return new WaitForSecondsRealtime(slowMoDuration);

        float t = 0f;
        while (t < returnDuration)
        {
            t += Time.unscaledDeltaTime;
            SetTimeScale(Mathf.Lerp(slowMoScale, 1f, t / returnDuration));
            yield return null;
        }

        SetTimeScale(1f);
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        // Scale the physics step with time, or the ragdoll gets choppy in slow-mo.
        Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
    }
}
```

### 7.3 How it works

- **Priority is the whole camera switch.** `PlayerLook` already flips `normalCamera` / `rollCamera` between 10 and -10. The death camera sits at -10 while alive and jumps to 20 on death, so it wins over both, and Cinemachine blends using the Custom Blends from §7.1.
- **Follow/LookAt are set at death time** rather than in the Inspector. While alive the camera is inactive anyway, and this keeps it pointed at whatever `Ragdoll` you wired.
- **`WaitForSecondsRealtime` / `unscaledDeltaTime`:** at timeScale 0.3, a normal `WaitForSeconds(1.2f)` would last 4 real seconds.
- **`fixedDeltaTime` scaling:** physics steps in *game* time. At timeScale 0.3 with the default step, physics would only update every ~3 render frames and the ragdoll would stutter. Scaling the step keeps it smooth. It's restored to the original value at the end.
- **`OnDisable` resets time**, so a scene unload mid-slow-mo can't leave the next scene slowed down.

---

## 8. Step 4 — `KillZone.cs`

### 8.1 Script

```csharp
using UnityEngine;

// Trigger volume that kills the player on entry. Pits, out-of-bounds, etc.
[RequireComponent(typeof(Collider))]
public class KillZone : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";

    [Header("Broadcast Events")]
    [SerializeField] private VoidEventChannelSO playerDiedEvent;

    // Runs when the component is first added: makes the collider a trigger for you.
    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
            playerDiedEvent.RaiseEvent();
    }
}
```

### 8.2 How it works

- A **`CharacterController` counts as a collider for triggers**, so `OnTriggerEnter` fires without the player needing a Rigidbody.
- `other` is the CC on the player root, so **the player root must be tagged `Player`**. `AudioManager` already checks that tag, so it probably is. Check it.
- It only *raises* the event and knows nothing about ragdolls or cameras. Later, guards catching you or fall damage can raise the same `PlayerDied`.
- Setup: empty GameObject → Box Collider → `KillZone` → drag in `PlayerDied`. Scale the box under the map or into pits.

---

## 9. Step 5 — guard ragdoll + `GuardDeath.cs`

> **Superseded 2026-11-04:** guards are only staggered (knocked down and get back up), never killed. Use [[Guard ragdoll and stagger - dev note]] instead. `GuardDeath` is not needed. The section below is kept for reference.

### 9.1 Editor

1. Open the guard prefab and run the **Ragdoll Wizard** on its model, the same as §5.1. Mass 70.
   - If all guards share **one skeleton**, you do this once. If Julia's NPC models (`NPC_Adult_2`, `NPC_Adult_5`…) have **different skeletons**, each needs its own pass (~½ day each).
2. Add **`Ragdoll`** to the model. Wire `animator` (the same one `NPC.animator` uses), `hipsBody` and `bones`.
3. Add **`GuardDeath`** to the guard root (the object with `Guard` / `NavMeshAgent`):
   - `ragdoll` → the Ragdoll above
   - `agent` → the NavMeshAgent
   - `disableOnDeath` → `Guard`, `FieldOfView`, `Hearing`, plus anything else that ticks (audio barks etc.)
   - `disableCollidersOnDeath` → the guard's main capsule collider, if it has one, so bullets/kicks/the player don't collide with an invisible standing capsule over the corpse

### 9.2 Script

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Turns a guard into a ragdoll. Called by whatever kills it (kick hit, later).
public class GuardDeath : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [SerializeField] private Ragdoll ragdoll;
    [SerializeField] private NavMeshAgent agent;

    [Tooltip("Guard, FieldOfView, Hearing, ...")]
    [SerializeField] private List<Behaviour> disableOnDeath = new();

    [Tooltip("The guard's main capsule, if it has one.")]
    [SerializeField] private List<Collider> disableCollidersOnDeath = new();

    [Header("Debug")]
    [SerializeField] private float debugKillForce = 300f;

    public bool IsDead { get; private set; }

    public void Die(Vector3 hitForce, Rigidbody hitBone = null)
    {
        if (IsDead)
            return;
        IsDead = true;

        // 1. Momentum from walking/chasing, read before the agent is turned off.
        Vector3 velocity = agent != null ? agent.velocity : Vector3.zero;

        // 2. Stop navigation. isStopped only works on an active agent on the NavMesh.
        if (agent != null)
        {
            if (agent.enabled && agent.isOnNavMesh)
                agent.isStopped = true;
            agent.enabled = false;
        }

        // 3. Stop AI + senses (behaviour tree ticks inside Guard).
        foreach (Behaviour b in disableOnDeath)
            if (b != null)
                b.enabled = false;

        foreach (Collider c in disableCollidersOnDeath)
            if (c != null)
                c.enabled = false;

        // 4. Go limp, keep momentum, apply the hit.
        ragdoll.Enable();
        ragdoll.SetVelocity(velocity);
        ragdoll.AddForce(hitForce, hitBone);
    }

    // Right-click the component header in the Inspector (Play mode) -> Debug Kill.
    [ContextMenu("Debug Kill (push backwards)")]
    private void DebugKill()
    {
        Die(-transform.forward * debugKillForce);
    }
}
```

### 9.3 How it works

- **It's the same structure as `PlayerDeath`, with a public `Die()` instead of an event.** Every guard is its own instance, so a shared `GuardDied` event would kill all of them at once. Whatever hits a guard calls `Die()` on *that* guard.
- **The NavMeshAgent must be disabled.** Otherwise it keeps snapping the root transform back onto the NavMesh while the body flies off.
- **`hitBone = null` → the force goes on the hips.** While alive the bone colliders are off, so a kick can't hit a specific limb. It hits the guard's main capsule, and the force goes to the hips. That's enough for v1. (Per-limb hits are in §11.)
- **`[ContextMenu]`** gives you a test button without needing the kick system to exist yet.

### 9.4 Hooking up the kick (later, sketch only)

When the `Kicking` state does its hit check (a sphere cast or overlap in front of the player), it would do:

```csharp
GuardDeath guard = hit.collider.GetComponentInParent<GuardDeath>();
if (guard != null)
    guard.Die(transform.forward * kickForce + Vector3.up * kickLift);
```

A little `Vector3.up` makes the guard lift off the ground instead of sliding along it.

---

## 10. Tuning & known gotchas

| Problem | Cause | Fix |
|---|---|---|
| Body explodes / shoots into the sky on death | bone colliders overlapping each other, or overlapping the CC capsule that's still on | Shrink the wizard colliders so they don't overlap at the joints. Check the CC really gets disabled in `Die()`. |
| Limbs stretch apart at high speed | joint solver can't keep up | Raise `solverIterations` (12 → 20). On each `CharacterJoint`, tick **Enable Projection**. |
| Body freezes in its last pose and slides | Animator still enabled | Check `Ragdoll.animator` is wired to the **right** Animator |
| Arms pass through the torso | Ragdoll vs Ragdoll collision is off | Collision matrix: Ragdoll × Ragdoll **on** |
| Limbs bend backwards | joint limits too loose / wrong axis | Adjust `CharacterJoint` Low/High Twist Limit and Swing Limits on knees/elbows |
| Body feels floaty / weightless | low mass or high drag | Mass 60–70 total. Rigidbody Linear Damping ~0, Angular Damping ~0.05. |
| Camera spins with the body | Follow Binding Mode follows target rotation | Binding Mode **World Space** (§7.1) |
| First frames show a spinning FPS view | FPS cam is parented to the head bone; blend starts from it | Cut blend, or 0.3 s Ease Out (§7.1) |
| Pause during slow-mo, then unpause → wrong speed | `PauseMenu` sets timeScale 0; `DeathCamera` overwrites it | Block pause while dead (`PauseMenu` checks `PlayerDeath.IsDead`), or make `DeathCamera` stop when paused |
| Unpause after death re-enables input | `InputController.ToggleInputs(false)` calls `Enable()` | Remember last state, skip re-enable when `Dead` (§4.2) |
| Footstep sounds when the corpse lands | foot scripts still active | Add footstep scripts to `disableOnDeath` |
| Parkour raycasts hit a dead guard's body | `Ragdoll` layer in a scanner's LayerMask | Remove `Ragdoll` from those masks (§4.3) |
| Death camera inside a wall | no deoccluder | `Cinemachine Deoccluder` extension, world layers only |

---

## 11. Later 

- **Restart:** fade to black → `SceneManager.LoadScene(current)` after ~3 s, or respawn at a checkpoint. A small `DeathRestart` script listening to `PlayerDied`.
- **Post-process on death:** a URP Volume with Color Adjustments (saturation −60) + Vignette. Blend its weight from 0 → 1 inside `DeathCamera.SlowMotion()`.
- **Camera Impulse:** `CinemachineImpulseSource.GenerateImpulse()` on death for a hit shake.
- **Fall damage:** in `PlayerController`, remember peak Y while `Falling`; on landing, if `peakY - currentY > deadlyFallHeight` → raise `PlayerDied`.
- **Guards catching the player** → raise `PlayerDied` from the chase sequence in `Guard`'s behaviour tree.
- **Per-limb kick hits:** keep bone colliders **on** while alive (on the `Ragdoll` layer, ignored by the player and parkour masks) so a sphere cast can hit `hit.rigidbody` → pass it as `hitBone`.
- **Active ragdoll on guards** (stagger, stumble, recover): joint drives (`ConfigurableJoint` slerp drive) pull the physical bones toward the animated pose. It builds on this `Ragdoll` component. Estimate 1–3 weeks.
