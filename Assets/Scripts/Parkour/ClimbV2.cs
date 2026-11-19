using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder;

[RequireComponent(typeof(CharacterController), typeof(ParkourScanner))]
public class ClimbV2 : MonoBehaviour, IPlayerInput
{
    [SerializeField] private Transform cameraTransform;
    private CharacterController characterController;
    private ParkourScanner scanner;
    private InputAction moveInput;
    private EPlayerState playerState;

    [Header("Climb Parameters")]
    [SerializeField] private float minClimbSpeed;
    [SerializeField] private float climbSpeed;
    [SerializeField] private float pingPongSpeed = 2f;
    [SerializeField] private bool blockClimb = false;
    private float cooldownTimer = 0f;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private Vector3EventChannelSO lockPlayerModelRotationEvent;
    [SerializeField] private TransformEventChannelSO onClimbPointUpdatedEvent;
    [SerializeField] private Vector3EventChannelSO onClimbPointUpdatedWallNormalEvent;
    [SerializeField] private BoolEventChannelSO CanClimbJumpEvent;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO freeLookCameraAngleChangedEvent;
    [SerializeField] private VoidEventChannelSO wallJumpEvent;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
        wallJumpEvent.OnEventRaised += LockClimb;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
        wallJumpEvent.OnEventRaised -= LockClimb;
    }
    private void Start()
    {
        characterController = GetComponent<CharacterController>();
        scanner = GetComponent<ParkourScanner>();
    }

    private void FixedUpdate()
    {
        if (playerState == EPlayerState.Hanging)
            return;

        cooldownTimer += Time.deltaTime;
        if (cooldownTimer < 0.7f)
        {
            return;
        }

        if(!scanner.ClimbableWallDetected && playerState == EPlayerState.Climbing)
        {
            cooldownTimer = 0;
            blockClimb = true;
            changePlayerStateEvent.RaiseEvent(EPlayerState.Falling);
        }

        if (blockClimb && characterController.isGrounded)
        {
            blockClimb = false;
        }

        if (playerState == EPlayerState.Jumping || playerState == EPlayerState.Falling)
        {
            if (scanner.ClimbableWallDetected && !blockClimb)
            {
                StartClimb();
            }
        }


        if (playerState != EPlayerState.Climbing)
            return;

        float climbSwaySpeed = Mathf.PingPong(Time.time * pingPongSpeed, climbSpeed);

        Vector2 moveVector = moveInput.ReadValue<Vector2>();
        Vector3 moveDir = transform.right * moveVector.x + transform.up * moveVector.y;
        Vector3 finalMove = (moveDir * (climbSwaySpeed + minClimbSpeed)) + transform.forward * 2.5f;

        characterController.Move(finalMove * Time.deltaTime);
    }
    public void OnJump(InputAction.CallbackContext ctx)
    {
        // ADD MORE JUMP MECHANICS DURING CLIMB HERE

        if (characterController.isGrounded && scanner.ClimbableWallDetected)
        {
            StartClimb();
        }
    }

    private void StartClimb()
    {
        Debug.Log("Start Climb");
        changePlayerStateEvent.RaiseEvent(EPlayerState.Climbing);

        // ORIGINAL!
        //onClimbPointUpdatedEvent.RaiseEvent(scanner.ClimbHit.transform);
        onClimbPointUpdatedWallNormalEvent.RaiseEvent(scanner.ClimbHit.normal);
        changePlayerSpeedEvent.RaiseEvent(0);
    }

    public void OnCrouch(InputAction.CallbackContext ctx)
    {
        if (playerState == EPlayerState.Climbing)
        {
            transform.rotation = cameraTransform.rotation;
            cooldownTimer = 0;
            blockClimb = true;
            changePlayerStateEvent.RaiseEvent(EPlayerState.Falling);
        }
    }

    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;


        if (playerState != EPlayerState.Climbing || playerState != EPlayerState.Hanging || playerState != EPlayerState.Jumping || playerState != EPlayerState.Falling)
        {
            Debug.Log("Stop Climb PlayerState Change");
        }
    }

    private void LockClimb()
    {
        StartCoroutine(LockClimbRoutine());
    }

    private IEnumerator LockClimbRoutine()
    {
        blockClimb = true;
        yield return new WaitForSeconds(0.1f);
        blockClimb = false;
    }

    public void Init(InputActionMap moveInputMap)
    {
        this.moveInput = moveInputMap.FindAction("move");
    }
}
