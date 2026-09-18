using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent (typeof(CharacterController))]
public class Climb : MonoBehaviour
{
    private CharacterController characterController;

    [Header("Climbing")]
    [SerializeField] private float scanDistance;
    [SerializeField] private float scanRadius;
    [SerializeField] private LayerMask climbLayers;

    [SerializeField] private EPlayerState playerState;

    private InputAction moveInput;
    private InputAction jumpInput;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private void OnEnable()
    {
        moveInput = InputSystem.actions["move"];
        jumpInput = InputSystem.actions["jump"];


        jumpInput.performed += Jumped;
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }
    private void OnDisable()
    {
        jumpInput.performed -= Jumped;
        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
    }
    private void Start()
    {
        characterController = GetComponent<CharacterController>();
    }
    private void FixedUpdate()
    {
        
    }
    private void Jumped(InputAction.CallbackContext ctx)
    {

    }
    private Transform FindNextClimbPoint(Vector2 scanDirection)
    {
        // Beware of Transforms inside walls!!

        Transform farthestClimbTransform = null;
        float longestClimbDistance = 0;

        Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.up) * scanDistance, Color.darkRed);
        RaycastHit[] climbPoints = Physics.SphereCastAll(transform.position, scanRadius, scanDirection, scanDistance, climbLayers);

        for (int i = 0; i < climbPoints.Length; i++)
        {
            float distance = Vector3.Distance(transform.position, climbPoints[i].transform.position);

            if (distance > longestClimbDistance)
            {
                farthestClimbTransform = climbPoints[i].transform;
                longestClimbDistance = distance;
            }
        }
        return farthestClimbTransform;
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
    }
}
