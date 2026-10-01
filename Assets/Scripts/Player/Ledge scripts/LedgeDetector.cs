using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

public class LedgeDetector : MonoBehaviour
{
    [Header("Ray 1 - wall in front")]
    [SerializeField] private float wallRayHeight = 1.4f;   // starts this far up from the player's feet
    [SerializeField] private float wallRayLength = 0.6f;   // how close you must be to grab

    [Header("Ray 2 - top edge")]
    [SerializeField] private float edgeRayStartHeight = 0.5f; // starts this far above the wall hit
    [SerializeField] private float edgeRayLength = 0.9f;      // how far down to look for the surface
    [SerializeField] private float minEdgeFlatness = 0.7f;    // 1 = only flat tops, lower = allow slopes

    [SerializeField] private LayerMask climbableMask = ~0;

    private const float EdgeRayInset = 0.1f;   // pull ray 2 back off the wall face so it clears the edge

    // --- Result, refreshed every frame ---
    public bool LedgeDetected { get; private set; }
    public Vector3 LedgePoint { get; private set; }   // where the hands grab: on the wall face, at edge height
    public Vector3 WallNormal { get; private set; }   // horizontal, points away from the wall

    // Snapshot of the last scan - used only by the gizmos.
    private Ray wallRay, edgeRay;
    private Ray edgeCheckRay;
    private bool wallRayHit, edgeRayHit;

    private bool isHanging = false;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    [Header("Broadcast Events")]
    [SerializeField] private FloatEventChannelSO onEdgeDetectedOnHangingEvent;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += CheckEdges;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= CheckEdges;
    }

    private void CheckEdges(EPlayerState playerState)
    {
        if (playerState == EPlayerState.Hanging)
            isHanging = true;
        else
            isHanging = false;
    }

    private void FixedUpdate()
    {
        BlockMoveIfEdgeFound();

        LedgeDetected = Scan();
    }

    private void BlockMoveIfEdgeFound()
    {
        // REFACTOR ME!
        if (isHanging)
        {
            InputAction moveInput = InputSystem.actions["move"];
            Vector2 moveVector = moveInput.ReadValue<Vector2>();
            Vector3 rayOrigin = transform.position + (moveVector.x * transform.right);
            edgeCheckRay = new Ray(rayOrigin + Vector3.up * wallRayHeight, transform.forward);

            if (Physics.Raycast(edgeCheckRay, out RaycastHit wall, wallRayLength, climbableMask, QueryTriggerInteraction.Ignore))
            {
                if(moveVector != Vector2.zero)
                    onEdgeDetectedOnHangingEvent.RaiseEvent(0);
            }
            else
            {
                onEdgeDetectedOnHangingEvent.RaiseEvent(moveVector.x);
            }
        }
    }

    // Runs the two rays. Fills LedgePoint / WallNormal and returns true only if both hit.
    private bool Scan()
    {
        ParkourObject parkourObject = null;
        wallRayHit = edgeRayHit = false;

        // Ray 1 - is there a wall in front of the chest?
        wallRay = new Ray(transform.position + Vector3.up * wallRayHeight, transform.forward);
        if (Physics.Raycast(wallRay, out RaycastHit wall, wallRayLength))
        {
            if(wall.transform.TryGetComponent<ParkourObject>(out var obj))
            {
                Debug.Log("BLAAH BLAAH BLAAH!1");
                if (Tools.IsInLayerMask(LayerMask.NameToLayer("LedgeClimb"), obj.parkourMask))
                {
                    Debug.Log("BLAAH BLAAH BLAAH!2");

                    Vector3 normal1 = Vector3.ProjectOnPlane(wall.normal, Vector3.up);
                    if (normal1.sqrMagnitude < 0.001f)
                        return false;   // hit a floor or ceiling, not a wall
                    normal1.Normalize();

                    Debug.Log("BLAAH BLAAH BLAAH!3");

                    Vector3 edgeStart1 = wall.point + Vector3.up * edgeRayStartHeight - normal1 * EdgeRayInset;
                    edgeRay = new Ray(edgeStart1, Vector3.down);
                    if (Physics.Raycast(edgeRay, out RaycastHit edge1, edgeRayLength))
                    {
                        edgeRayHit = true;
                    }
                    else
                        return false;

                    Debug.Log("BLAAH BLAAH BLAAH!4");

                    LedgePoint = new Vector3(wall.point.x, edge1.point.y, wall.point.z);
                    WallNormal = normal1;
                    Debug.Log("BLAAH BLAAH BLAAH!5");
                    return true;

                }
            }

        }

        wallRayHit = true;

        // Keep only the horizontal part of the wall's normal, so "face the wall" is a plain turn.
        Vector3 normal = Vector3.ProjectOnPlane(wall.normal, Vector3.up);
        if (normal.sqrMagnitude < 0.001f) return false;   // hit a floor or ceiling, not a wall
        normal.Normalize();

        // Ray 2 - from just above the wall hit, look straight down for the top edge.
        Vector3 edgeStart = wall.point + Vector3.up * edgeRayStartHeight - normal * EdgeRayInset;
        edgeRay = new Ray(edgeStart, Vector3.down);
        if (!Physics.Raycast(edgeRay, out RaycastHit edge, edgeRayLength, climbableMask, QueryTriggerInteraction.Ignore))
            return false;
        edgeRayHit = true;

        if (Vector3.Dot(edge.normal, Vector3.up) < minEdgeFlatness) return false;   // sloped or underside

        // Grab point: horizontally at the wall face, vertically at the top edge.
        LedgePoint = new Vector3(wall.point.x, edge.point.y, wall.point.z);
        WallNormal = normal;
        return true;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(edgeCheckRay.origin, edgeCheckRay.direction);

        Gizmos.color = wallRayHit ? Color.green : Color.yellow;
        Gizmos.DrawRay(wallRay.origin, wallRay.direction * wallRayLength);

        Gizmos.color = edgeRayHit ? Color.green : (wallRayHit ? Color.red : Color.gray);
        Gizmos.DrawRay(edgeRay.origin, edgeRay.direction * edgeRayLength);

        if (LedgeDetected)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(LedgePoint, 0.06f);
            Gizmos.DrawRay(LedgePoint, WallNormal * 0.4f);
        }
    }
}