# Player Respawn

In-place respawn: when the player dies they ragdoll, the death camera plays, and after a short
delay they come back to life at the last checkpoint they reached (or the start spawn point).
The scene is **not** reloaded, so guards and the world keep their state.

| Step | What | Status |
|---|---|---|
| 1 | Revive + respawn at one fixed spawn point | ✅ done, tested |
| 2 | Checkpoints move the spawn point | ✅ done, tested |
| 3 | Fade to black around the respawn | ⏳ code is in this doc ([Step 3 code](#step-3-code)) — **not in the project yet** |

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

**Mouse rotates DeathCam/DEBUG/other objects too** — Player is nested under another object. Move it to the top level.

---

## Known issues / todo

- Camera blends from the body back to the first-person camera after respawn — Step 3 fade hides it.
- PlayerLook may keep its own look direction and override the spawn point's facing. Untested.
- Unpausing during Slide/Roll re-enables Move/Jump (older bug, not respawn related).
- Possible later: checkpoint order numbers (only a higher number can replace the current one),
  or "nearest reached checkpoint" instead of "last touched".
