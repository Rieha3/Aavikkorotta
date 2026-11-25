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
    [Tooltip("Label of the SceneArrival point in the NEXT scene, e.g. CastleTop. Empty = the scene's normal start.")]
    [SerializeField] private string arrivalId;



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

        SceneTravel.ArrivalId = arrivalId;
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