using System.Drawing;
using UnityEngine;
using UnityEngine.InputSystem;


public class ParkourScanner : MonoBehaviour, IPlayerInput
{
    [Header("References")]
    private InputAction moveInput;

    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform shoulderPoint;
    [SerializeField] private Transform waistPoint;
    [SerializeField] private Transform kneePoint;
    [SerializeField] private Transform groundPoint;

    [Header("Ray 1 - wall in front")]
    [SerializeField] private float wallRayHeight = 1.4f;   // 
    [SerializeField] private float wallRayLength = 0.6f;   // how close you must be to grab
    [SerializeField] private float edgeCheckRayLength = 1f;   // check if ledge stops on horizontal
    [SerializeField] private float edgeCheckRayHeightOffset = 0.1f;

    [Header("Ray 2 - top edge")]
    [SerializeField] private float edgeRayStartHeight = 0.5f; // starts this far above the wall hit
    [SerializeField] private float edgeRayLength = 0.9f;      // how far down to look for the surface
    [SerializeField] private float minEdgeFlatness = 0.7f;    // 1 = only flat tops, lower = allow slopes

    [SerializeField] private LayerMask ledgeMask = ~0;

    [Header("Climb")]
    [SerializeField] private float climbScanRadius = 0.5f;
    [SerializeField] private float climbScanDistance = 0.75f;
    public RaycastHit ClimbHit { get; private set; }

    [SerializeField] private bool useRaySphereForClimb = false;
    [SerializeField] private LayerMask climbMask = ~0;


    [Header("Wallrun")]
    [SerializeField] private float wallCheckRayLength = 1f;

    [field: SerializeField] public static bool WallRunRightDetected { get; private set; }
    [field: SerializeField] public static bool WallRunLeftDetected { get; private set; }

    [SerializeField] private LayerMask wallrunMask = ~0;

    public RaycastHit RightWallrunHit { get; private set; }
    public RaycastHit LeftWallrunHit { get; private set; }

    private const float EdgeRayInset = 0.1f;   // pull ray 2 back off the wall face so it clears the edge

    // --- Results, refreshed every frame ---
    public bool LedgeDetected { get; private set; }
    public bool EdgeDetected { get; private set; }
    [field: SerializeField] public bool ClimbableWallDetected { get; private set; }
    [field: SerializeField] public static bool SaveVaultFound { get; private set; }

    public Transform LedgeTransform { get; private set; }   // where the hands grab: on the wall face, at edge height
    public static Vector3 LedgePoint { get; private set; }   // where the hands grab: on the wall face, at edge height
    public Vector3 WallNormal { get; private set; }   // horizontal, points away from the wall

    // Snapshot of the last scan - used only by the gizmos.
    private Ray wallRay, edgeRay;
    private Ray edgeCheckRay;
    private bool wallRayHit, edgeRayHit;
    private bool isHanging = false;

    public static float hangingHeight = 0f;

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
        ClimbableWallDetected = ScanClimbable();
        SaveVaultFound = SaveVaultPossible();
        LedgeDetected = ScanLedge();
        EdgeDetected = BlockMoveIfEdgeFound();


        // Ultimately check only when jumping
        WallRunLeftDetected = CheckWallRun(RayDirection.Left);
        WallRunRightDetected = CheckWallRun(RayDirection.Right);
    }

    private bool SaveVaultPossible()
    {
        if (Physics.Raycast(kneePoint.transform.position, transform.forward, out RaycastHit hit2, climbScanDistance, ledgeMask))
        {
            return true;
        }

        return false;
    }

    private bool BlockMoveIfEdgeFound()
    {
        // REFACTOR ME!
        if (isHanging)
        {
            Vector2 moveVector = moveInput.ReadValue<Vector2>();
            float ledgeHeight = shoulderPoint.position.y - transform.position.y;

            if(LedgeTransform != null)
            {
                MeshRenderer renderer = LedgeTransform.GetComponent<MeshRenderer>();
                Vector3 size = renderer.bounds.size;
                ledgeHeight = LedgeTransform.position.y + (size.y / 2) - 0.01f;
                hangingHeight = ledgeHeight;
            }

            Vector3 horizontal = new(transform.position.x, 0, transform.position.z);
            
            Debug.Log("MoveVector: " + moveVector + " ledgeHeight: " + ledgeHeight);
            Vector3 rayOrigin = horizontal + (moveVector.x * transform.right * 0.5f) + new Vector3(0, LedgePoint.y - 0.01f + edgeCheckRayHeightOffset, 0);
            edgeCheckRay = new Ray(rayOrigin, transform.forward);

            if (Physics.Raycast(edgeCheckRay, out RaycastHit wall, wallRayLength, ledgeMask, QueryTriggerInteraction.Ignore))
            {
                Debug.Log("EDGE NOT FOUND YET");
                if (moveVector != Vector2.zero)
                {
                    onEdgeDetectedOnHangingEvent.RaiseEvent(0);
                    return false;
                }
            }
            else
            {
                Debug.Log("EDGE FOUND!" + moveVector.x);
                onEdgeDetectedOnHangingEvent.RaiseEvent(moveVector.x);
                return true;
            }
        }
        return false;
    }

    // Runs the two rays. Fills LedgePoint / WallNormal and returns true only if both hit.
    private bool ScanLedge()
    {
        Debug.Log("Ledge Finding...");

        wallRayHit = edgeRayHit = false;

        // Ray 1 - is there a wall in front of the chest?
        wallRay = new Ray(transform.position + Vector3.up * wallRayHeight, transform.forward);
        if (!Physics.Raycast(wallRay, out RaycastHit wall, wallRayLength, ledgeMask, QueryTriggerInteraction.Ignore))
        {
            LedgeTransform = null;
            return false;
        }
        wallRayHit = true;

        // Keep only the horizontal part of the wall's normal, so "face the wall" is a plain turn.
        Vector3 normal = Vector3.ProjectOnPlane(wall.normal, Vector3.up);
        if (normal.sqrMagnitude < 0.001f) return false;   // hit a floor or ceiling, not a wall
        normal.Normalize();

        // Ray 2 - from just above the wall hit, look straight down for the top edge.
        Vector3 edgeStart = wall.point + Vector3.up * edgeRayStartHeight - normal * EdgeRayInset;
        edgeRay = new Ray(edgeStart, Vector3.down);
        if (!Physics.Raycast(edgeRay, out RaycastHit edge, edgeRayLength, ledgeMask, QueryTriggerInteraction.Ignore))
            return false;
        edgeRayHit = true;

        if (Vector3.Dot(edge.normal, Vector3.up) < minEdgeFlatness) return false;   // sloped or underside

        // Grab point: horizontally at the wall face, vertically at the top edge.
        LedgePoint = new Vector3(wall.point.x, edge.point.y, wall.point.z);

        LedgeTransform = wall.transform;
        WallNormal = normal;

        Debug.Log("Ledge Found");
        return true;
    }
    private bool ScanClimbable()
    {
        if (useRaySphereForClimb && Physics.SphereCast(shoulderPoint.transform.position, climbScanRadius, playerRig.transform.forward, out RaycastHit hit, climbScanDistance, climbMask))
        {
            ClimbHit = hit;
            return true;
        }
        else if(Physics.Raycast(shoulderPoint.transform.position, transform.forward,out RaycastHit hit2, climbScanDistance, climbMask))
        {
            ClimbHit = hit2;
            return true;
        }
        return false;
    }
    // ORIGINAL
    //private bool CheckWallRun(RayDirection rayDirection)
    //{
    //    RaycastHit hit;
    //    if (rayDirection == RayDirection.Right)
    //    {
    //        Debug.DrawRay(waistPoint.position, waistPoint.TransformDirection(Vector3.right + Vector3.forward) * wallCheckRayLength, UnityEngine.Color.mediumSpringGreen);
    //        if (Physics.Raycast(waistPoint.position, waistPoint.TransformDirection(Vector3.right + Vector3.forward), out hit, wallCheckRayLength, wallrunMask))
    //        {
    //            WallRunRightDetected = true;
    //            RightWallrunHit = hit;
    //            return true;
    //        }
    //        return false;
    //    }
    //    else if (rayDirection == RayDirection.Left)
    //    {
    //        Debug.DrawRay(waistPoint.position, waistPoint.TransformDirection(Vector3.left + Vector3.forward) * wallCheckRayLength, UnityEngine.Color.mediumSpringGreen);
    //        if (Physics.Raycast(waistPoint.position, waistPoint.TransformDirection(Vector3.left + Vector3.forward), out hit, wallCheckRayLength, wallrunMask))
    //        {
    //            WallRunLeftDetected = true;
    //            LeftWallrunHit = hit;
    //            return true;
    //        }
    //        return false;
    //    }
    //    return false;
    //}
    private bool CheckWallRun(RayDirection rayDirection)
    {
        RaycastHit hit;
        if (rayDirection == RayDirection.Right)
        {
            Debug.DrawRay(waistPoint.position, waistPoint.TransformDirection(Vector3.right + (Vector3.forward / 2)) * wallCheckRayLength, UnityEngine.Color.mediumSpringGreen);
            if (Physics.Raycast(waistPoint.position, waistPoint.TransformDirection(Vector3.right + (Vector3.forward / 2)), out hit, wallCheckRayLength, wallrunMask))
            {
                WallRunRightDetected = true;
                RightWallrunHit = hit;
                return true;
            }
            return false;
        }
        else if (rayDirection == RayDirection.Left)
        {
            Debug.DrawRay(waistPoint.position, waistPoint.TransformDirection(Vector3.left + (Vector3.forward / 2)) * wallCheckRayLength, UnityEngine.Color.mediumSpringGreen);
            if (Physics.Raycast(waistPoint.position, waistPoint.TransformDirection(Vector3.left + (Vector3.forward / 2)), out hit, wallCheckRayLength, wallrunMask))
            {
                WallRunLeftDetected = true;
                LeftWallrunHit = hit;
                return true;
            }
            return false;
        }
        return false;
    }

    public void Init(InputActionMap moveInputMap)
    {
        this.moveInput = moveInputMap.FindAction("move");
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = UnityEngine.Color.red;
        Gizmos.DrawRay(edgeCheckRay.origin, edgeCheckRay.direction * wallRayLength);

        Gizmos.color = wallRayHit ? UnityEngine.Color.green : UnityEngine.Color.yellow;
        Gizmos.DrawRay(wallRay.origin, wallRay.direction * wallRayLength);

        Gizmos.color = edgeRayHit ? UnityEngine.Color.green : (wallRayHit ? UnityEngine.Color.red : UnityEngine.Color.gray);
        Gizmos.DrawRay(edgeRay.origin, edgeRay.direction * edgeRayLength);

        Gizmos.color = UnityEngine.Color.red;

        if(useRaySphereForClimb)
            Gizmos.DrawWireSphere(shoulderPoint.transform.position + playerRig.transform.forward * climbScanDistance, climbScanRadius);
        else
            Gizmos.DrawRay(shoulderPoint.transform.position, playerRig.transform.forward * climbScanDistance);



        if (LedgeDetected)
        {
            Gizmos.color = UnityEngine.Color.cyan;
            Gizmos.DrawSphere(LedgePoint, 0.06f);
            Gizmos.DrawRay(LedgePoint, WallNormal * 0.4f);
        }
        if (EdgeDetected)
        {
            Gizmos.color = UnityEngine.Color.green;
            Gizmos.DrawRay(edgeCheckRay.origin, edgeCheckRay.direction * wallRayLength);
        }
        if(ClimbableWallDetected)
        {
            Gizmos.color = UnityEngine.Color.green;
            if(useRaySphereForClimb)
                Gizmos.DrawWireSphere(shoulderPoint.transform.position + playerRig.transform.forward * climbScanDistance, climbScanRadius);
            else
                Gizmos.DrawRay(shoulderPoint.transform.position, playerRig.transform.forward * climbScanDistance);
        }   


    }
}
