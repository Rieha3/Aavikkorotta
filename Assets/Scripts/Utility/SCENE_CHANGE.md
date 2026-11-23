# Scene changer

Walk into a zone (door, gate, end of level) → screen fades to black → next scene loads.

| Step | What | Status |
|---|---|---|
| 1 | `SceneChanger.cs`: trigger zone + fade + load | ⏳ code is in this doc — **not in the project yet** |

## How it works

```
Player walks into the trigger (Player tag, same check as KillZone)
  → ignored if the player is dead (ragdoll falling in) or a change already started
  → Fade Group (black CanvasGroup) goes alpha 0 → 1 in Fade Time
      real time, so death slow-mo doesn't stretch it; frozen while paused
  → SceneManager.LoadScene(Scene Name)
  → new scene starts. If it has the team's LoadingScreen, that one starts black
    and fades in, so it looks like one continuous fade.
```

- Same thing the team already does: `MainMenuController` and `PauseMenu` both use
  `SceneManager.LoadScene(name)`.
- Pausing during the fade is safe: the fade freezes, and if the scene loads while paused,
  `PauseMenu.OnDestroy` resets `Time.timeScale` / `IsPaused` (team's code already does this).
- `ChangeScene()` is public, so a UI button's OnClick or a UnityEvent can trigger it too.
- The player arrives wherever the Player is placed in the new scene. (Several entry points
  per scene = later, see the end.)

## New file `Assets/Scripts/Utility/SceneChanger.cs`

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Trigger zone that loads another scene. Player walks in → fade to black → LoadScene.
// Needs a Collider with Is Trigger on. ChangeScene() can also be called from a button/UnityEvent.
public class SceneChanger : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Exact scene name, e.g. Inside_Castle. Must be in File → Build Profiles → Scene List.")]
    [SerializeField] private string sceneName;

    [Header("Fade (optional)")]
    [Tooltip("CanvasGroup on a full-screen black Image, alpha 0. Empty = load instantly without a fade.")]
    [SerializeField] private CanvasGroup fadeGroup;
    [Tooltip("Real-time seconds to fade to black.")]
    [SerializeField] private float fadeTime = 1f;

    private bool changing;

    private void OnTriggerEnter(Collider other)
    {
        // Only the Player root (CharacterController) has the Player tag. Ragdoll bones and guards don't.
        if (!other.CompareTag("Player"))
            return;

        // Dead body sliding into the zone doesn't count.
        PlayerDeath playerDeath = other.GetComponentInChildren<PlayerDeath>();
        if (playerDeath != null && playerDeath.IsDead)
            return;

        ChangeScene();
    }

    public void ChangeScene()
    {
        if (changing)
            return; // already going, don't start twice

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneChanger: scene \"{sceneName}\" not found. Check the name and that " +
                           "it's in File → Build Profiles → Scene List.", this);
            return;
        }

        changing = true;
        StartCoroutine(FadeAndLoad());
    }

    private IEnumerator FadeAndLoad()
    {
        if (fadeGroup != null)
        {
            fadeGroup.blocksRaycasts = true; // no clicking UI under the black screen
            float t = 0f;
            while (t < fadeTime)
            {
                if (!PauseMenu.IsPaused)
                    t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Clamp01(t / Mathf.Max(0.01f, fadeTime));
                yield return null;
            }
            fadeGroup.alpha = 1f;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            return;

        Gizmos.color = new Color(0.2f, 0.5f, 1f, 0.4f); // blue = exit (KillZone is red)
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
    }
}
```

## Wiring

### 1. The black fade screen (once per scene)

1. Hierarchy → right click → **UI → Canvas**. Name it `SceneFadeCanvas`.
   - Canvas → **Sort Order 900** (above the HUD and DeathScreen, under LoadingScreen's 32000).
2. Right click `SceneFadeCanvas` → **UI → Image**. Name it `Black`.
   - Rect Transform → anchor preset **stretch/stretch** (Alt+click the bottom right one),
     Left/Top/Right/Bottom all **0**.
   - Color → **black**, alpha 255.
   - **Raycast Target off**.
3. Select `Black` → Add Component → **Canvas Group**:
   - **Alpha 0**, **Interactable off**, **Blocks Raycasts off**.
   (Alpha 0 = invisible until the fade starts. Don't untick the GameObject, the script fades the alpha.)

One fade canvas per scene is enough, every SceneChanger in that scene can use it.

### 2. The zone

1. Hierarchy → **Create Empty**, name it e.g. `Exit_To_Castle`, put it in the doorway.
2. Add Component → **Box Collider** → **Is Trigger on**. Size it so the player really walks
   through it (blue gizmo shows it).
3. Add Component → **SceneChanger**:

   | Field | Value |
   |---|---|
   | Scene Name | exact name of the scene file without `.unity`, e.g. `Inside_Castle` |
   | Fade Group | the `Black` object (its Canvas Group) |
   | Fade Time | 1 |

### 3. Build list

**File → Build Profiles → Scene List** → **Add Open Scenes** in the target scene, or drag the
`.unity` file in. Right now the list has CityScene, the two audio sandboxes, MainMenuScene,
Bazaar_Maz and Terrain_Bazaar_Maz 1. `Inside_Castle` and `Bazaar_Maz_Guard_Test` are **not**
in it. (`ProjectSettings/EditorBuildSettings.asset` changes, the team shares that file, mention it
when you commit.)

### 4. In the target scene (optional, looks nicer)

Drop `Assets/Prefabs/Tero/LoadingScreen.prefab` into the target scene. It starts black and fades
in, so fade-out + load + fade-in is seamless. Without it the new scene just pops in.

## Testing

1. Walk into the zone → screen fades to black over 1 s → target scene loads, player can move.
2. Die so the ragdoll slides into the zone → nothing happens.
3. Walk in, press Esc during the fade → fade freezes; resume → continues and loads.
   Also let it load while paused → new scene is not frozen (timeScale 1).
4. Wrong Scene Name → red Console error `SceneChanger: scene "..." not found`, no load,
   you can keep playing.
5. Fade Group empty → loads instantly, no errors.

## Troubleshooting

| Problem | Fix |
|---|---|
| Nothing happens when walking in | Box Collider **Is Trigger** on? Player root tagged **Player**? Zone big enough? Is the Console showing the "not found" error? |
| "not found" error | Name must match the file exactly (spaces, `1`, capitals): `Terrain_Bazaar_Maz 1`. And the scene must be in the Build Profiles Scene List. |
| Fade doesn't show | Fade Group empty, or `SceneFadeCanvas` Sort Order lower than another full-screen canvas, or the `Black` object is unticked. |
| Black screen stays in the new scene | The fade canvas was made DontDestroyOnLoad or is in a prefab that's in both scenes with alpha saved as 1. Alpha must be 0 in the scene. |
| New scene has two NPC_Managers' worth of guards / odd guard list | NPCManager is DontDestroyOnLoad: the first one stays alive across scenes and the new scene's one removes itself. Guards still register to the surviving one, so it works; just don't be surprised the Inspector shows the old object. |

## Later (not now)

- **Several entry points per scene** (castle front door vs back door): give SceneChanger a
  `spawnPointName` string, store it in a static field before loading, and a small script in the
  new scene moves the player to the object with that name in Start.
- **Lock player input during the fade** so you can't walk back out mid-fade.
