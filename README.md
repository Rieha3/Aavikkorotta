# Aavikkorotta
FPS parkour peli aavikko teemalla



## 1. Movement — `PlayerController`

- **Horizontal movement** via WASD / Left Stick, relative to where the player is facing
- **Sprint** on Left Shift / Left-Stick press — swaps `walkSpeed` → `runSpeed`
- **Jump** on Space / South button — only fires when grounded, applied in one place
- **Uses `CharacterController.Move`**, not physics/Rigidbody
- **Gravity accumulates** while airborne; resets on landing

### Grounded stick (`groundedGravity`)

A small constant **downward** velocity (`-2`) held while grounded.

- Keeps `CharacterController.isGrounded` steady instead of flickering
- Makes the player follow downhill slopes instead of launching off them
- Not sensitive — anything `-1` to `-5` works

---

## 2. Look — `PlayerLook`

- **Yaw** (left/right) rotates the **whole body** — this is what re-aims movement
- **Pitch** (up/down) rotates the **camera only**, clamped to `±pitchLimit` (85°)
- **Mouse and gamepad both work** out of the box (one `Look` action, two bindings)
- **Cursor lock** toggle lives here (`lockCursor`)

### Mouse vs gamepad feel

They're different kinds of value, so they're scaled differently:

| Source | What it gives | How it's scaled |
|---|---|---|
| Mouse | pixels moved this frame | `× mouseSensitivity` only |
| Gamepad stick | how far it's pushed (a rate) | `× gamepadSensitivity × deltaTime` |

The script picks which one is active every frame automatically.

---

## 3. Input

From the project-wide Input Actions asset (`InputSystem.actions[...]`), no
`PlayerInput` component.

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD | Left Stick |
| Sprint | Left Shift | Left-Stick press |
| Jump | Space | South button |
| Look | Mouse move | Right Stick |

**Naming rule:** the action name must match exactly (case doesn't matter, the
word does). Asking for `"run"` when the action is `Sprint` returns nothing and
crashes on the first frame. Real names: `Move`, `Sprint`, `Jump`, `Look`.


Known / later

- **SOMETHING TO KNOW AHEAD OF TIME** — `CharacterController.isGrounded` can't
  support coyote time, jump buffering or slope handling. Need to swap out for something else by then.
- **Parkour moves** (vault, wall-run, mantle) will temporarily take Y control
  from movement and pitch/yaw control from look while they play — prolly needs movement-state enums later date.
- **Mouse feel drifts a little with framerate** (raw per-frame delta). Fixable
  later by switching the binding to `<Mouse>/delta` and normalizing.