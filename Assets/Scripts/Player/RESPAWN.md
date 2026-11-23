# Player Respawn

In-place respawn: when the player dies they ragdoll, the death camera plays, and after a short
delay they come back to life at the last checkpoint they reached (or the start spawn point).
The scene is **not** reloaded, so guards and the world keep their state.

| Step | What | Status |
|---|---|---|
| 1 | Revive + respawn at one fixed spawn point | ✅ done, tested |
| 2 | Checkpoints move the spawn point | ✅ done, tested |
| 3 | Fade to black around the respawn | ⏳ code is in this doc ([Step 3 code](#step-3-code)) — **not in the project yet** |
| 4 | KillZone: trigger volume that kills the player (fall off map, pits, water) | ⏳ code is in this doc ([Step 4](#step-4--killzone)) — **not in the project yet** |
| 5 | Death screen: "You died" + Continue button respawns (replaces the timer) | ⏳ code is in this doc ([Step 5](#step-5--death-screen)) — **not in the project yet** |

| 6 | Guards reset to their start when the player respawns — own script, team's Guard/NPCManager untouched | ⏳ code is in this doc ([Step 6](#step-6--guards-reset-on-respawn)) — **not in the project yet** |

Steps 4, 5 and 6 don't need Step 3. Do them in any order; with Step 3 in, Continue fades as well.

---

## How it works

Everything talks through the existing player state events. Nothing calls DeathCamera or
InputController directly; they react to the state changing.

```
DEATH
  Health hits 0  ──or──  K key (editor/dev builds)
        │
        ▼
  PlayerDeath.Die()
    - raises state = Dead
    - CharacterController off
    - first-person-hidden renderers visible
    - Ragdoll.Enable() + keeps momentum
        │
        ▼  (state Dead is broadcast on OnPlayerStateChanged)
  ├─ InputController  → turns ALL player input off
  ├─ DeathCamera      → takes camera priority, slow motion
  └─ PlayerRespawn    → starts the respawn timer (respawnDelay, real time, paused = frozen)

CHECKPOINT (any time while alive)
  Player (tag "Player") enters a Checkpoint trigger
    → Checkpoint raises CheckpointReached (TransformEventChannelSO) with its spawn point
    → PlayerRespawn sets spawnPoint = that transform

RESPAWN (timer finished)
  PlayerRespawn → PlayerDeath.Revive(spawnPoint.position, spawnPoint.rotation)
    1. Ragdoll.Disable()          bones back to original parents, Animator on
    2. teleport to spawn point    (done while CharacterController is still OFF,
                                   an enabled CC would override the move)
    3. CharacterController on
    4. first-person renderers back to their old shadow mode
    5. Health.Revive()            full HP, IsDead false, FallTime 0, regen restarted
    6. raises state = Idle
        │
        ▼  (state Idle is broadcast)
  ├─ InputController  → turns all player input back on
  └─ DeathCamera      → priority back to live, time scale 1, ready for next death
```

### Which checkpoint do I respawn at?

The **last one you walked through**. Not the nearest, never one you haven't reached.

| What you did | Respawn at |
|---|---|
| No checkpoint touched yet | start `SpawnPoint` |
| CP1 | CP1 |
| CP1 → CP2 | CP2 |
| CP2, then walked back through CP1 | CP2 (each checkpoint fires only once) |
| Same, but CP1 has **Reactivate** ticked | CP1 |

---

## Files

| File | Role |
|---|---|
| `Ragdoll/PlayerRespawn.cs` | **New.** Remembers the current spawn point, waits after death, then calls `PlayerDeath.Revive()`. **One per scene**, on its own object — not on the Player, not on checkpoints. |
| `Ragdoll/Checkpoint.cs` | **New.** Trigger volume; raises `CheckpointReached` with its spawn point when the Player enters. Gizmo: yellow = not reached, green = reached, line = facing. |
| `Ragdoll/PlayerDeath.cs` | `Die()` (existing) and `Revive(position, rotation)` (new) — undoes Die in reverse order. New `health` field. |
| `../Combat/Health.cs` | `Revive()` (new) — Health's setters are private, so only Health can reset itself. |
| `Ragdoll/DeathCamera.cs` | Resets itself when the state leaves Dead, so the death cam plays again on the next death. |
| `Input/InputController.cs` | Re-enables the whole Player input map when leaving Dead. Also: unpausing while dead no longer turns input back on (`isDead` flag). |
| `../UI/ScreenFade.cs` | **Step 3, code in this doc, not in the project yet.** Fades a fullscreen black image in/out. |
| `Ragdoll/KillZone.cs` | **Step 4, code in this doc, not in the project yet.** Trigger that kills the player through Health. |
| `../UI/DeathScreen.cs` | **Step 5, code in this doc, not in the project yet.** "YOU DIED" panel + Continue button → `PlayerRespawn.RespawnNow()`. |
| `Ragdoll/NPCRespawnReset.cs` | **Step 6, code in this doc, not in the project yet.** Death → switches listed guards off (their own OnDisable runs ResetGuard); respawn → clears `playerDead`, switches them back on. Doesn't change Guard or NPCManager. |

---

## Wiring

### Hierarchy overview

```
Player                 ← Player prefab, TOP LEVEL (PlayerDeath, Health...)
DeathCam               ← top level
PlayerRespawn          ← PlayerRespawn script (only one in the scene)
SpawnPoint             ← empty, no script (start position)
Checkpoint_01          ← Box Collider (Is Trigger) + Checkpoint script
   └ Spawn            ← empty, no script (where you appear)
Checkpoint_02          ← Box Collider (Is Trigger) + Checkpoint script
   └ Spawn            ← empty, no script
FadeCanvas             ← Step 3: Canvas + ScreenFade script
   └ Black            ← Step 3: Image + Canvas Group
```

> **Player must be at the top level of the Hierarchy**, not a child of a separator/folder
> object (e.g. `--------Player--------`). Several scripts use `transform.root` (PlayerLook,
> LedgeClimb, AnimationConroller, RotateBodyToMoveDir, footsteps, AudioManager). If Player is
> nested, the mouse rotates the parent object and ledge/animation scripts can't find the
> CharacterController. Separators work fine by just sitting *above* the objects in the list.

### Step 1 — respawn

1. On the Player's **PlayerDeath** component → drag the Player's **Health** into the **Health** slot.
2. Empty GameObject **`SpawnPoint`** on the floor at the level start. Blue arrow = facing.
3. Empty GameObject **`PlayerRespawn`** → Add Component → `PlayerRespawn`:

   | Field | Drag in |
   |---|---|
   | Player Death | the Player in the scene |
   | Spawn Point | `SpawnPoint` |
   | Respawn Delay | 3 (keep above ~1.7 s = death cam slow-mo length) |
   | On Player State Changed Event | `Assets/Scripts/Events/EventChannels/OnPlayerStateChanged.asset` — **not** `ChangePlayerState` |
   | Checkpoint Reached Event | `CheckpointReached.asset` (step 2; empty = always the start spawn) |

### Step 2 — checkpoints

1. **Event asset (once per project):** in `Assets/Scripts/Events/EventChannels/`,
   right-click → Create → Events → **Transform EventChannel** → name it `CheckpointReached`.
   (There is no "checkpoint event" type — the generic Transform channel *is* it, the name makes it the checkpoint one.)
2. Drag `CheckpointReached` into **PlayerRespawn → Checkpoint Reached Event**.
3. **Each checkpoint:**
   - Empty GameObject `Checkpoint_01` → Add Component → **Box Collider**, tick **Is Trigger**,
     size it to cover the path the player walks through.
   - Add Component → **Checkpoint**:

     | Field | Drag in |
     |---|---|
     | Spawn Point | an empty **child** on the floor, blue arrow = facing (empty = the box's centre, may float) |
     | Reactivate | off (on = becomes active again every time you pass it) |
     | Checkpoint Reached Event | `CheckpointReached.asset` — **same asset** as on PlayerRespawn |

### Step 3 — fade (code below in [Step 3 code](#step-3-code))

Plan: when the respawn timer runs out → fade to black → `Revive()` while the screen is black →
short hold so the camera finishes switching back to first person → fade back in.
`ScreenFade` uses unscaled time so the death slow-mo doesn't slow the fade. If
**PlayerRespawn → Screen Fade** is left empty, respawn works exactly like now (no fade).

1. Hierarchy → right-click → UI → **Canvas**, rename `FadeCanvas`.
   - Canvas: Render Mode **Screen Space – Overlay**, **Sort Order 100** (above HUD and pause menu)
   - Remove the **Graphic Raycaster** (the fade should never block clicks)
2. Right-click `FadeCanvas` → UI → **Image**, rename `Black`.
   - Color: black, alpha 255
   - Rect Transform: anchor preset **stretch/stretch** (Alt+click the bottom-right one), Left/Top/Right/Bottom all 0
   - **Raycast Target** off
   - Add Component → **Canvas Group**: Alpha **0**, Interactable off, Blocks Raycasts off
3. `FadeCanvas` → Add Component → **ScreenFade**:

   | Field | Drag in |
   |---|---|
   | Fade Group | the `Black` object's Canvas Group |
   | Fade Out Time | 0.5 s (to black) |
   | Fade In Time | 0.5 s (back to game) |

4. **PlayerRespawn → Screen Fade** → drag `FadeCanvas`.
5. Optional: **PlayerRespawn → Black Hold Time** ≈ 0.3 s — how long it stays black after Revive
   (covers the camera blend from the body back to first person).

Timing: the fade-out starts when Respawn Delay ends, so total death → control ≈
Respawn Delay + Fade Out + Black Hold + Fade In (3 + 0.5 + 0.3 + 0.5 ≈ 4.3 s).

#### Step 3 code

Write these yourself, then do the wiring above. The code is only in this doc, it is **not** in the project yet.

**New file `Assets/Scripts/UI/ScreenFade.cs`** (create the `UI` folder if it doesn't exist)

```csharp
using System.Collections;
using UnityEngine;

// Fullscreen fade. Owns one CanvasGroup on a black Image and fades its alpha.
// Real time, so the death slow-mo doesn't slow it; freezes while the game is paused.
public class ScreenFade : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [Tooltip("Canvas Group on the fullscreen black Image.")]
    [SerializeField] private CanvasGroup fadeGroup;

    [Header("Timing (real-time seconds)")]
    [SerializeField] private float fadeOutTime = 0.5f;
    [SerializeField] private float fadeInTime = 0.5f;

    private void Awake()
    {
        fadeGroup.alpha = 0f; // start see-through, even if left black in the editor
    }

    // Use from another coroutine: yield return screenFade.FadeOut();
    public IEnumerator FadeOut() => FadeTo(1f, fadeOutTime);
    public IEnumerator FadeIn()  => FadeTo(0f, fadeInTime);

    private IEnumerator FadeTo(float target, float duration)
    {
        float start = fadeGroup.alpha;
        float t = 0f;
        while (t < duration)
        {
            if (!PauseMenu.IsPaused)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Lerp(start, target, t / duration);
            }
            yield return null;
        }
        fadeGroup.alpha = target; // land exactly on 0 or 1
    }
}
```

**Changes to `Assets/Scripts/Player/Ragdoll/PlayerRespawn.cs`**

1. Add these fields under the `[Header("Timing")]` block:

```csharp
    [Header("Fade (optional)")]
    [Tooltip("Empty = no fade, respawn snaps like before.")]
    [SerializeField] private ScreenFade screenFade;
    [Tooltip("Real-time seconds the screen stays black after Revive. Hides the camera switching back to first person.")]
    [SerializeField] private float blackHoldTime = 0.3f;
```

2. Replace the whole `RespawnAfterDelay()` method with these two methods:

```csharp
    private IEnumerator RespawnAfterDelay()
    {
        // 1. Let the death cam play.
        yield return WaitRealtime(respawnDelay);

        // 2. Fade to black (skipped if no ScreenFade is wired).
        if (screenFade != null)
            yield return screenFade.FadeOut();

        // 3. Revive while nobody can see the teleport.
        playerDeath.Revive(spawnPoint.position, spawnPoint.rotation);

        // Clear it NOW, not after the fade-in: if the player dies again during the fade-in
        // (e.g. spawned on spikes), the next death must be able to start a new respawn.
        respawnRoutine = null;

        // 4. Stay black a moment while the camera switches back, then fade in.
        if (screenFade != null)
        {
            yield return WaitRealtime(blackHoldTime);
            yield return screenFade.FadeIn();
        }
    }

    // Real time (slow-mo must not stretch the wait), but frozen while paused.
    private IEnumerator WaitRealtime(float seconds)
    {
        float waited = 0f;
        while (waited < seconds)
        {
            if (!PauseMenu.IsPaused)
                waited += Time.unscaledDeltaTime;
            yield return null;
        }
    }
```

What changed vs. step 2: the old wait loop moved into `WaitRealtime()` so it can be reused for the
black hold; `yield return screenFade.FadeOut()` makes this coroutine wait until the fade finishes
(Unity runs a yielded IEnumerator as a nested coroutine); `respawnRoutine = null` moved to right
after `Revive()`.

---

## Step 4 — KillZone

A trigger box. When the Player walks or falls into it, the player dies through **Health**, the
same path as lethal fall damage. Using Health instead of calling `PlayerDeath.Die()` directly
keeps `Health.IsDead` in sync, so regen stops and `Revive()` resets it properly. Only the
`Player` tag counts: ragdoll bones are Untagged, so the body landing in the zone after death
does nothing, and guards are never killed (stagger-only rule).

### New file `Assets/Scripts/Player/Ragdoll/KillZone.cs`

```csharp
using UnityEngine;

// Trigger volume that kills the player on entry (bottom of the map, pits, deep water...).
// Needs a Collider with "Is Trigger" on, on the same GameObject.
[RequireComponent(typeof(Collider))]
public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // Only the Player root (CharacterController) has the Player tag. Ragdoll bones and guards don't.
        if (!other.CompareTag("Player"))
            return;

        // Kill through Health so Health.IsDead and regen stay correct. HealthMax is always enough.
        Health health = other.GetComponentInChildren<Health>();
        if (health != null)
        {
            if (!health.IsDead)
                health.TakeDamage(health.HealthMax);
            return;
        }

        // No Health on the player: die directly.
        PlayerDeath playerDeath = other.GetComponentInChildren<PlayerDeath>();
        if (playerDeath != null)
            playerDeath.Die();
    }

    // Scene view helper: see-through red box where the kill zone is.
    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            return;
        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
    }
}
```

### Wiring
1. Empty GameObject `KillZone_Bottom` → Add Component → **Box Collider**, tick **Is Trigger**.
2. Add Component → **KillZone**. It has no fields.
3. Size it:
   - **Under the whole map** (falling through the terrain or off the edge): position about 20 m
     below the lowest ground, Box Collider size 1100 × 10 × 1100 for the 1 km terrain.
   - **Pits / water:** a box filling the pit, top surface a bit below where the player can still stand.
4. Duplicate for more zones. No event assets needed.

> Make sure no kill zone overlaps a **SpawnPoint** or checkpoint **Spawn**. You would respawn
> straight into it and die again.

---

## Step 5 — Death screen

When the player dies: the death cam plays, then a panel shows **YOU DIED** and a **Continue**
button. Clicking Continue respawns at the last checkpoint. The respawn timer is turned off
(new tick box), so nothing happens until Continue is pressed.

How it fits in:
```
state = Dead  →  DeathScreen waits Show Delay (real time, paused = frozen)
              →  panel on, cursor free, Continue selected (gamepad A works)
Continue      →  DeathScreen hides panel, locks cursor
              →  PlayerRespawn.RespawnNow()  →  same respawn as the timer used (with fade if Step 3 is in)
state = Idle  →  DeathScreen makes sure the panel is off
```

### Changes to `Assets/Scripts/Player/Ragdoll/PlayerRespawn.cs`

1. Add this field under `respawnDelay` in the `[Header("Timing")]` block:

```csharp
    [Tooltip("On: no timer. The DeathScreen's Continue button respawns the player.")]
    [SerializeField] private bool waitForContinue = false;
```

2. In `OnPlayerStateChanged`, add `|| waitForContinue` to the early return:

```csharp
        if (state != EPlayerState.Dead || respawnRoutine != null || waitForContinue)
            return;
        respawnRoutine = StartCoroutine(RespawnAfterDelay(respawnDelay));
```

3. Give `RespawnAfterDelay` a `delay` parameter and use it in place of `respawnDelay` inside it:
   - Step 2 version: `private IEnumerator RespawnAfterDelay(float delay)` and `while (waited < delay)`
   - Step 3 version: `private IEnumerator RespawnAfterDelay(float delay)` and `yield return WaitRealtime(delay);`

4. Add this public method (the Continue button calls it through DeathScreen):

```csharp
    // Respawn right now, skipping the delay. Used by the DeathScreen's Continue button.
    public void RespawnNow()
    {
        if (!playerDeath.IsDead || respawnRoutine != null)
            return;
        respawnRoutine = StartCoroutine(RespawnAfterDelay(0f));
    }
```

The timer and the button now run the same coroutine. The button just waits 0 s, so the fade
from Step 3 works for both without duplicated code.

### New file `Assets/Scripts/UI/DeathScreen.cs` (create the `UI` folder if it doesn't exist)

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

// "YOU DIED" panel. Shows after the death cam, Continue respawns the player.
// Lives on the DeathCanvas (always active); only the panel child is turned on and off.
public class DeathScreen : MonoBehaviour
{
    [Header("Wire in Inspector")]
    [Tooltip("The panel child (text + button). Starts hidden.")]
    [SerializeField] private GameObject deathPanel;
    [Tooltip("Selected when the panel opens, so gamepad/keyboard can press it.")]
    [SerializeField] private GameObject continueButton;
    [SerializeField] private PlayerRespawn playerRespawn;

    [Header("Timing")]
    [Tooltip("Real-time seconds from death to the panel showing. Death cam slow-mo is ~1.7 s.")]
    [SerializeField] private float showDelay = 2f;

    [Header("Listening to Events")]
    [Tooltip("OnPlayerStateChanged, the same asset PlayerRespawn uses.")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private Coroutine showRoutine;

    private void Awake()
    {
        deathPanel.SetActive(false);
    }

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
            if (showRoutine == null && !deathPanel.activeSelf)
                showRoutine = StartCoroutine(ShowAfterDelay());
        }
        else if (state == EPlayerState.Idle)
        {
            // Revived (by Continue or anything else): make sure the panel is gone.
            Hide();
        }
    }

    private IEnumerator ShowAfterDelay()
    {
        // Real time so the death slow-mo doesn't stretch it, frozen while paused.
        float waited = 0f;
        while (waited < showDelay)
        {
            if (!PauseMenu.IsPaused)
                waited += Time.unscaledDeltaTime;
            yield return null;
        }
        showRoutine = null;

        deathPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(continueButton);
        }
    }

    // Hook this to the Continue button's OnClick().
    public void OnContinuePressed()
    {
        Hide();
        playerRespawn.RespawnNow();
    }

    private void Hide()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }
        if (!deathPanel.activeSelf)
            return;

        deathPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}
```

### Wiring

Hierarchy:
```
DeathCanvas            ← Canvas + Canvas Scaler + Graphic Raycaster + DeathScreen
   └ DeathPanel        ← Image (dark, see-through), starts INACTIVE
       ├ DiedText      ← TextMeshPro "YOU DIED"
       └ ContinueButton← Button - TextMeshPro, text "Continue"
```

1. Hierarchy → right-click → UI → **Canvas**, rename `DeathCanvas`.
   - Render Mode **Screen Space – Overlay**, **Sort Order 50**: above the HUD, **below** the
     pause menu and FadeCanvas (100).
   - Canvas Scaler: **Scale With Screen Size**, 1920 × 1080.
   - **Keep** the Graphic Raycaster, otherwise the button can't be clicked.
   - The scene needs an **EventSystem**. The pause menu probably made one already; if there
     isn't one, UI → Event System.
2. Right-click `DeathCanvas` → UI → **Image**, rename `DeathPanel`.
   - Stretch/stretch anchor (Alt+click bottom-right preset), Left/Top/Right/Bottom 0.
   - Color black, alpha about 150.
3. Right-click `DeathPanel` → UI → **Text - TextMeshPro**, rename `DiedText`.
   - Text `YOU DIED`, font size about 96, centered, color dark red or sand, Pos Y about 100.
   - (Import the TMP Essentials if Unity asks.)
4. Right-click `DeathPanel` → UI → **Button - TextMeshPro**, rename `ContinueButton`.
   - Size 300 × 70, Pos Y about −80, child text `Continue`.
5. `DeathCanvas` → Add Component → **DeathScreen**:

   | Field | Drag in |
   |---|---|
   | Death Panel | `DeathPanel` |
   | Continue Button | `ContinueButton` |
   | Player Respawn | the `PlayerRespawn` object |
   | Show Delay | 2 |
   | On Player State Changed Event | `OnPlayerStateChanged.asset` — **not** `ChangePlayerState` |

6. `ContinueButton` → Button → **On Click ()** → **+** → drag `DeathCanvas` into the slot →
   function **DeathScreen → OnContinuePressed**.
7. **PlayerRespawn → Wait For Continue** → ✅ tick.
8. Untick `DeathPanel` (inactive) so it's hidden in the Scene view too. DeathScreen also hides
   it on Awake, so it's fine if you forget.

---

## Step 6 — Guards reset on respawn

**One new script, no changes to the team's `Guard.cs` or `NPCManager.cs`.** It only uses things
those scripts already have public, plus the guard's own `OnDisable`/`OnEnable`.

**Problem before this step:**
- Guards only noticed the player died if *their own* hit killed them (`AttackStrategy` sets
  `guard.playerDead = true`). Fall damage, KillZone and the K key → guards kept chasing the body.
- `playerDead` was never set back to `false`, so a guard that killed you had its
  "Player Alive Sequence" (seeing/hearing/investigating) switched off forever after respawn.
- Guards stayed wherever they were when you died.

**The trick:** a script outside Guard can't tell a guard "stop chasing the body" (`playerDetected`
is private, and FieldOfView is a coroutine that keeps running even if the component is disabled).
But switching the guard's GameObject **off** does it all, using the team's own code:
```
state = Dead      →  Find Guards Automatically on: list = every Guard in the scene (incl. inactive)
                  →  wait Hide Delay (real time, paused = frozen)
                  →  every listed guard that is active and not knocked down: SetActive(false)
                       Guard.OnDisable (team's code) → unregister from NPCManager + ResetGuard():
                       full health, Calm, forget the player, back to its spawn position, tree reset
                       (NavMeshAgent is off while inactive, so ResetGuard's transform.position move is safe)
first state after →  (= respawned) every listed guard: playerDead = false
Dead                 hidden guards: SetActive(true)
                       Guard.OnEnable (team's code) → register to NPCManager again; vision restarts
                  →  Use NPC Manager Reset on: NPCManager.Instance.ResetAllNPCs() (guards + civilians,
                       next frame). A guard knocked down → only ResetAllCivilians() (ResetGuard would
                       teleport the ragdoll)
```
Limits (from staying out of Guard.cs):
- Guards **vanish** while you're dead. With Hide Delay = DeathScreen's Show Delay (2 s) it happens
  as the panel appears. Until then they may stand around / swing at the body (harmless, you're dead).
- Facing isn't reset, `ResetGuard()` only resets position.
- Knocked-down guards (`GuardKnockdown.IsDown`) are left alone (switching a ragdoll off and on
  breaks it); they only get `playerDead` cleared.

### New file `Assets/Scripts/Player/Ragdoll/NPCRespawnReset.cs`

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Resets guards (and optionally civilians) around a player death WITHOUT changing Guard or NPCManager.
// Death:   after hideDelay, every listed guard is switched off. Guard.OnDisable (team's code) already
//          calls ResetGuard(): calm, forgets the player, back to spawn.
// Respawn: playerDead cleared, guards switched back on (Guard.OnEnable registers them to NPCManager again).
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
```

### Wiring

Guards are in `Bazaar_Maz_Guard_Test` (7 × GuardV2) and `Inside_Castle` (1 × GuardV2).
`Terrain_Bazaar_Maz 1` has none yet; add the component there when guards arrive.

1. Select the **`PlayerRespawn`** object → Add Component → **NPCRespawnReset**. (Keeps the
   respawn things together; its own empty object works too.)
2. Fill it in:

   | Field | Drag in |
   |---|---|
   | Find Guards Automatically | on (default) = finds every guard itself when you die |
   | Guards | leave **empty** when the box above is on (fills in while playing). Box off = drag guards in by hand (tip below) |
   | Use NPC Manager Reset | on = also calls the team's `NPCManager.ResetAllNPCs()` on respawn (guards + civilians). Needs an NPC_Manager in the scene, skipped without one |
   | Hide Delay | 2 (same as DeathScreen Show Delay); 0 = guards vanish instantly |
   | On Player State Changed Event | `OnPlayerStateChanged.asset` — **not** `ChangePlayerState` |

   **Tip for the hand-made list:** click the 🔒 lock at the top right of the Inspector, then select all
   guards in the Hierarchy (Ctrl+click) and drag them together onto the **Guards** title. Unlock after.
3. Guards must be **GuardV2.prefab**. The old `Guard.prefab` has empty Register/Unregister Guard
   Event slots, and the team's `Guard.OnEnable` throws a NullReferenceException when switched back on.
4. Find Guards Automatically off + new guard added to the scene later → add it to the list too,
   or it won't reset. With the box on, nothing to do.

---

## Testing

**Step 1**
1. Play, walk away from SpawnPoint.
2. Press **K** → ragdoll + death cam + slow-mo.
3. ~3 s later → standing at SpawnPoint; move, jump and mouse look all work.
4. Press **K** again → death cam plays again, respawn works again.
5. Pause while dead, unpause → ragdoll must not react to mouse/keys.
6. Die from a big fall (goes through Health) → after respawn, Health shows full in the Inspector
   and landing doesn't cause extra fall damage. K skips Health, so this is the only test of `Health.Revive()`.

**Step 2**

7. Walk through a checkpoint → Console: `Checkpoint reached: ...`, gizmo turns green,
   PlayerRespawn's **Spawn Point** field changes (watch it in the Inspector while playing).
   Press K → respawn at the checkpoint, not the start.
8. Walk back through an older checkpoint, press K → still respawn at the newest one.

**Step 3**

9. Press K → screen fades to black after the death cam, you never see the teleport or the
   camera sliding back, then fades in at the spawn point.
10. Pause during the fade → fade freezes, unpause → continues. Screen must never stay black.

**Step 4**

11. Walk or fall into a KillZone → ragdoll + death cam, exactly like a lethal fall. Health shows
    0 / IsDead in the Inspector, and full again after respawn.
12. Respawn and walk around → you don't die again on the spot, the body falling into the zone
    after death doesn't trigger anything.

**Step 5**

13. Press K → death cam, then after ~2 s the panel with YOU DIED + Continue, mouse cursor visible.
    Nothing respawns on its own.
14. Click Continue → panel gone, respawn at the last checkpoint, mouse locked again, look and move work.
15. Die again → the panel shows again (it must work every time, not just the first).
16. Gamepad: when the panel opens, Continue is highlighted; A presses it.
17. Pause (Esc) while the panel is up → pause menu on top; resume → panel still there, cursor still free.

**Step 6** (in `Bazaar_Maz_Guard_Test`)

18. Get a guard chasing you, press **K** → ~2 s later (Hide Delay) the guards disappear.
19. Respawn → guards are back at their start positions, Calm, patrolling. Select a guard while
    playing: **Player Dead** is off. NPC_Manager's guard list has them again.
20. Let a guard **kill** you → respawn → that guard can still see/hear you and react (the old bug).
21. Same with a KillZone or fall death while chased.
22. Kick a guard down, die, respawn → it stays down where it was, no errors in the Console.
23. Hide Delay 0 → guards vanish at the moment of death.
24. Leave **Guards** empty, die while playing → the list fills in with all 7 guards (watch the
    NPCRespawnReset Inspector).
---

## Troubleshooting

**Checkpoint doesn't work** — walk through it and check the Console:

| Console line | If missing |
|---|---|
| `CheckpointReached Raised` (the event channel logs this itself) | Trigger not firing or Checkpoint's event slot empty. Check: Box Collider **Is Trigger** on, box big enough that you really pass through it, layers collide (Edit → Project Settings → Physics → Layer Collision Matrix). |
| `Checkpoint reached: <name>` | PlayerRespawn has a **different** asset (or none) in Checkpoint Reached Event — both must be the same `CheckpointReached`. |
| Both lines appear, still spawn at start | Watch PlayerRespawn's Spawn Point field while playing; if it changes but you still spawn at start, report it. |

To see *what* touches a checkpoint, temporarily add this as the first line of `Checkpoint.OnTriggerEnter`:
`Debug.Log($"{name} touched by '{other.name}' tag '{other.tag}'");`

**PlayerRespawn has no Checkpoint Reached Event field / can't find Checkpoint in Add Component** —
Unity hasn't compiled the new code. Ctrl+R in Unity, and fix any red error in the Console
(any compile error anywhere blocks all new code).

**KillZone does nothing** — the Box Collider needs **Is Trigger** on, and the zone must be on a
layer that collides with the Player's layer (Physics → Layer Collision Matrix). Use the same
debug line as for Checkpoint (above) in `KillZone.OnTriggerEnter`.

**Continue button can't be clicked** — DeathCanvas is missing its Graphic Raycaster, there's no
EventSystem in the scene, or another canvas with Raycast Target images (e.g. the FadeCanvas
Black image) sits on top. FadeCanvas's Black must have Raycast Target off.

**Death panel never shows** — DeathScreen's event slot has `ChangePlayerState` instead of
`OnPlayerStateChanged`, or `DeathCanvas` itself is inactive (only `DeathPanel` should be).

**Mouse rotates DeathCam/DEBUG/other objects too** — Player is nested under another object. Move it to the top level.

---

## Known issues / todo

- Camera blends from the body back to the first-person camera after respawn — Step 3 fade hides it.
- PlayerLook may keep its own look direction and override the spawn point's facing. Untested.
- Unpausing during Slide/Roll re-enables Move/Jump (older bug, not respawn related).
- Possible later: checkpoint order numbers (only a higher number can replace the current one),
  or "nearest reached checkpoint" instead of "last touched".
