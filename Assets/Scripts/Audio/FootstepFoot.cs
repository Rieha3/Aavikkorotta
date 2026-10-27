using UnityEngine;

public class FootstepFoot : MonoBehaviour
{
    [Header("Ääni")]
    [Tooltip("Äänen nimen alku. Perään liitetään pinta, esim. Footstep_Stone")]
    public string soundPrefix = "Footstep_";
    public SurfaceKind defaultSurface = SurfaceKind.Stone;

    [Header("Jalan tunnistus")]
    public LayerMask groundMask = ~0;
    public float touchDistance = 0.3f;
    public float releaseDistance = 0.4f;
    public float minTimeBetweenSteps = 0.15f;
    public float minPlayerSpeed = 0.5f;

    [Tooltip("Kuinka kauan liikkeen jälkeen askel vielä sallitaan (sekunteina). Tämä tekee yksittäisistä askelista kuuluvia.")]
    public float moveGraceTime = 0.35f;

    [Header("Pelaaja")]
    public Transform playerRoot;

    [Header("Testaus")]
    public bool showDebug = true;

    private bool footDown;
    private float lastStepTime;
    private float lastMoveTime = -10f;
    private Vector3 lastRootPos;

    private void Start()
    {
        if (playerRoot == null) playerRoot = transform.root;
        lastRootPos = playerRoot.position;

        if (showDebug)
            Debug.Log("FootstepFoot käynnistyi: " + gameObject.name + ", scene: " + gameObject.scene.name);
    }

    private void LateUpdate()
    {
        // Muistetaan, milloin pelaaja viimeksi liikkui.
        Vector3 delta = playerRoot.position - lastRootPos;
        delta.y = 0f;
        float rawSpeed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        lastRootPos = playerRoot.position;

        if (rawSpeed > minPlayerSpeed)
            lastMoveTime = Time.time;

        bool recentlyMoving = Time.time - lastMoveTime < moveGraceTime;

        float distance = DistanceToGround();

        if (!footDown && distance <= touchDistance)
        {
            footDown = true;

            if (recentlyMoving && Time.time - lastStepTime > minTimeBetweenSteps)
            {
                lastStepTime = Time.time;
                PlayStep();
            }
        }
        else if (footDown && distance >= releaseDistance)
        {
            footDown = false;
        }
    }

    private float DistanceToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1f,
            groundMask, QueryTriggerInteraction.Ignore))
        {
            return hit.distance - 0.1f;
        }
        return 999f;
    }

    private string GetSurfaceName()
    {
        Collider[] zones = Physics.OverlapSphere(
            transform.position, 0.1f, ~0, QueryTriggerInteraction.Collide);

        foreach (Collider zone in zones)
        {
            if (!zone.isTrigger) continue;
            FootstepSurface s = zone.GetComponentInParent<FootstepSurface>();
            if (s != null) return s.SurfaceName;
        }

        Vector3 origin = transform.position + Vector3.up * 0.1f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1f,
            groundMask, QueryTriggerInteraction.Ignore))
        {
            FootstepSurface s = hit.collider.GetComponentInParent<FootstepSurface>();
            if (s != null) return s.SurfaceName;
        }

        return defaultSurface.ToString();
    }

    private void PlayStep()
    {
        string surface = GetSurfaceName();

        if (showDebug)
            Debug.Log("ASKEL LAUKESI: " + soundPrefix + surface);

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("FootstepFoot: AudioManager puuttuu scenestä.");
            return;
        }

        AudioManager.Instance.PlaySFXAtPosition(soundPrefix + surface, transform.position);
    }
}