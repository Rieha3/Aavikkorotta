using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;


[RequireComponent(typeof(CharacterController))]
public class VaultV2 : MonoBehaviour
{
    [Header("Drag these in the Inspector")]
    [SerializeField] private PlayerController playerController; // switched off during the vault

    [Header("State event channels")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;    // raise -> ask PlayerState to switch (same asset LedgeClimb uses)
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent; // subscribe -> track the current state for the block-list
    [SerializeField] private FloatEventChannelSO onChangePlayerSpeedEvent;        // optional: hands incoming speed back to PlayerController on landing

    [Header("Detection")]
    [SerializeField] private float obstacleRayHeight = 0.6f;   // waist height - the band a vaultable sits in
    [SerializeField] private float reach = 0.9f;               // how close to the obstacle you must be
    [SerializeField] private float landing = 0.6f;             // how far past the obstacle face the down-ray sits
    [SerializeField] private float topRayStartHeight = 1.4f;   // down-ray starts this far above the obstacle hit...
    [SerializeField] private float topRayLength = 2.0f;        // ...and scans down this far for the top
    [SerializeField] private float minFlatness = 0.7f;         // 1 = only flat tops, lower = allow slopes
    [SerializeField] private float maxVaultHeight = 1.3f;      // taller than this = a climb, not a vault -> refuse
    [SerializeField] private LayerMask vaultMask = ~0;         // set to the LedgeClimb layer in the Inspector

    [Header("Move")]
    [SerializeField] private float minVaultDuration = 0.15f;   // fastest possible vault - full sprint into a low obstacle
    [SerializeField] private float maxVaultDuration = 0.5f;    // slowest possible vault - walking or standing still
    [SerializeField] private float minExitSpeed = 3f;          // never hand back a near-zero speed, it kills the flow
    [SerializeField] private AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float standUp = 1.0f;             // capsule centre above the surface at the end
    [SerializeField] private float cooldown = 0.3f;            // ignore Jump briefly after a vault

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    private CharacterController cc;
    private InputAction jumpInput;

    private EPlayerState state = EPlayerState.Moving;      // this script's phase (Moving / Vaulting)
    private EPlayerState sharedState = EPlayerState.None;  // last value heard on the broadcast channel
    private float lastVaultAt = -99f;

    private Ray frontRay, downRay;          // last-scan snapshot, gizmos only
    private bool frontRayHit, downRayHit;

    private void OnEnable()
    {
        if (onPlayerStateChangedEvent != null)
            onPlayerStateChangedEvent.OnEventRaised += HandleSharedStateChanged;
    }

    private void OnDisable()
    {
        if (onPlayerStateChangedEvent != null)
            onPlayerStateChangedEvent.OnEventRaised -= HandleSharedStateChanged;

        // Safety net: if we get disabled mid-vault (death, level unload, state
        // machine yanked out from under us), don't leave the player stuck with
        // cc/playerController permanently off.
        if (state == EPlayerState.Vaulting)
        {
            if (cc != null) cc.enabled = true;
            if (playerController != null) playerController.enabled = true;
            state = EPlayerState.Moving;
        }
    }

    private void Start()
    {
        cc = GetComponent<CharacterController>();
        jumpInput = InputSystem.actions["Jump"];

        if (jumpInput == null)
            Debug.LogError($"{nameof(VaultV2)} on {name}: no 'Jump' action found in InputSystem.actions.", this);
    }

    private void HandleSharedStateChanged(EPlayerState s) => sharedState = s;

    private void Update()
    {
        if (StateBusy()) return;  // another parkour move owns the player
        if (ParkourScanner.SaveVaultFound)
        {
            if (TryFindLanding(transform.position + Vector3.up, out Vector3 landingPos1))
                StartCoroutine(VaultRoutine(landingPos1));
        }
        if (state != EPlayerState.Moving) return;      // already vaulting
        if (Time.time - lastVaultAt < cooldown) return;
        if (!cc.isGrounded) return;                    // grounded only - LedgeClimb owns the airborne case
        if (jumpInput == null || !jumpInput.WasPressedThisFrame()) return;

        if (debugLogs) Debug.Log("TryFindLanding");

        if (TryFindLanding(out Vector3 landingPos))
            StartCoroutine(VaultRoutine(landingPos));
    }

    // Block-list: shared states owned by another parkour move. None / Idle /
    // Moving / Crouching all fall through as "free to vault".
    private bool StateBusy()
    {
        switch (sharedState)
        {
            case EPlayerState.Hanging:
            case EPlayerState.Vaulting:
            case EPlayerState.WallRunning:
            case EPlayerState.Sliding:
            case EPlayerState.Climbing:
                return true;
            default:
                return false;
        }
    }

    // Ray forward for a low obstacle, then ray down past it for the top surface.
    // Fills 'landingPos' and returns true only if both hit and the top is flat + low enough.
    private bool TryFindLanding(out Vector3 landingPos)
    {
        landingPos = default;
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        // Ray 1 - low obstacle straight in front of the body (pitch-independent).
        frontRay = new Ray(transform.position + Vector3.up * obstacleRayHeight, flatForward);
        frontRayHit = Physics.Raycast(frontRay, out RaycastHit front, reach, vaultMask, QueryTriggerInteraction.Ignore);
        if (!frontRayHit) return false;   // nothing to vault - don't raycast down from a garbage point

        // Ray 2 - from past the obstacle face and up a bit, look straight down for the top.
        Vector3 downRayOrigin = front.point + flatForward * landing + Vector3.up * topRayStartHeight;
        downRay = new Ray(downRayOrigin, Vector3.down);
        downRayHit = Physics.Raycast(downRay, out RaycastHit top, topRayLength, vaultMask, QueryTriggerInteraction.Ignore);
        if (!downRayHit) return false;    // obstacle's there but no surface found past it - don't guess

        if (debugLogs) Debug.Log("RAY: " + top.collider.name);

        if (Vector3.Dot(top.normal, Vector3.up) < minFlatness) return false;      // sloped or underside
        if (top.point.y - transform.position.y > maxVaultHeight) return false;    // too tall for a vault

        landingPos = top.point + Vector3.up * standUp;
        return true;
    }
    private bool TryFindLanding(Vector3 scanPoint, out Vector3 landingPos)
    {
        if(sharedState != EPlayerState.Jumping)
        {
            landingPos = Vector3.zero;
            return false;
        }

        landingPos = default;
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

        // Ray 1 - low obstacle straight in front of the body (pitch-independent).
        // MAGIC NUMBER IS THE KNEE POINT!!
        frontRay = new Ray(transform.position + new Vector3(0, 0.4f, 0) * obstacleRayHeight, flatForward);
        frontRayHit = Physics.Raycast(frontRay, out RaycastHit front, reach, vaultMask, QueryTriggerInteraction.Ignore);
        Debug.Log("TRYFIND: no frontrayhit");
        if (!frontRayHit) return false;   // nothing to vault - don't raycast down from a garbage point


        // Ray 2 - from past the obstacle face and up a bit, look straight down for the top.
        Vector3 downRayOrigin = front.point + flatForward * landing + Vector3.up * topRayStartHeight;
        downRay = new Ray(downRayOrigin, Vector3.down);
        downRayHit = Physics.Raycast(downRay, out RaycastHit top, topRayLength, vaultMask, QueryTriggerInteraction.Ignore);
        Debug.Log("TRYFIND: nosurface");
        if (!downRayHit) return false;    // obstacle's there but no surface found past it - don't guess


        if (debugLogs) Debug.Log("RAY: " + top.collider.name);

        if (Vector3.Dot(top.normal, Vector3.up) < minFlatness) return false;      // sloped or underside
        Debug.Log("TRYFIND:  too tall");
        if (top.point.y - transform.position.y > maxVaultHeight) return false;    // too tall for a vault

        landingPos = top.point + Vector3.up * standUp;
        return true;
    }

    private IEnumerator VaultRoutine(Vector3 landingPos)
    {
        state = EPlayerState.Vaulting;
        changePlayerStateEvent?.RaiseEvent(EPlayerState.Vaulting);   // ask PlayerState to switch

        // Grab momentum before we take collision away - this is what makes a
        // sprint-vault fast and a standstill-vault slow instead of always the same.
        Vector3 planarVelocity = Vector3.ProjectOnPlane(cc.velocity, Vector3.up);
        float incomingSpeed = planarVelocity.magnitude;

         //if (playerController != null) playerController.enabled = false;   // stop it calling Move
         cc.enabled = false;                                              // obstacle can't block the lerp

        Vector3 start = transform.position;
        float distance = Vector3.Distance(start, landingPos);
        float speedForDuration = Mathf.Max(incomingSpeed, 0.01f);        // avoid divide-by-zero standing still
        float duration = Mathf.Clamp(distance / speedForDuration, minVaultDuration, maxVaultDuration);

        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = easing.Evaluate(Mathf.Clamp01(time / duration));
            transform.position = Vector3.Lerp(start, landingPos, t);
            yield return null;
        }
        transform.position = landingPos;

        cc.enabled = true;
        if (playerController != null) playerController.enabled = true;    // hand control back

        // Hand momentum back so the player doesn't re-accelerate from zero after landing.
        if (onChangePlayerSpeedEvent != null)
            onChangePlayerSpeedEvent.RaiseEvent(Mathf.Max(incomingSpeed, minExitSpeed));

        // release - like LedgeClimb, raise Moving. Only if we're still the owner
        // (skip if something else changed the shared state out from under us).
        if (sharedState == EPlayerState.Vaulting)
            changePlayerStateEvent?.RaiseEvent(EPlayerState.Moving);

        lastVaultAt = Time.time;
        state = EPlayerState.Moving;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = frontRayHit ? Color.green : Color.yellow;
        Gizmos.DrawRay(frontRay.origin, frontRay.direction * reach);

        Gizmos.color = downRayHit ? Color.cyan : (frontRayHit ? Color.red : Color.gray);
        Gizmos.DrawRay(downRay.origin, downRay.direction * topRayLength);
    }
}