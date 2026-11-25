using System.Collections;
using Unity.GraphToolkit.Editor;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.LowLevel;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController), typeof(PlayerState))]
public class PlayerController : MonoBehaviour, IPlayerInput
{
    [SerializeField] private RotateBodyToMoveDir rotateBodyToMoveDir;
    [SerializeField] private Transform wallJumpDirection;
    private CharacterController characterController;
    private PlayerState playerState;
    private InputAction moveInput;

    [Header("Variables")]
    [SerializeField] private float startBoost = 1f;
    [SerializeField] private float startSpeed = 0.2f;
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float maxRunSpeed = 9.0f;
    [SerializeField] private float maxBackwardSpeed = 4.0f;
    [SerializeField] private float hangMoveSpeed = 2.0f;
    [SerializeField] private float crouchSpeed = 4.5f;
    [SerializeField] private float acceleration = 1f;
    [SerializeField] private float deceleration = 5f;

    [SerializeField] private float JumpForce = 8.0f;
    [SerializeField] private float targetGravity = 20.0f;
    [SerializeField] private float currentGravity = 20.0f;
    [SerializeField] private float groundedGravity = -2.0f;
    [SerializeField] private bool canJumpFromClimb = false;

    [SerializeField] private float hangOffset = 1.8f;

    public bool isWalking = false;
    [SerializeField] private bool jumped = false;
    [SerializeField] public bool stopGravity = false;
    [SerializeField] private float currentMoveSpeed = 0.0f;
    [SerializeField] private Vector3 moveDirection = Vector3.zero;
    [SerializeField] private Vector3 wallBounce = Vector3.zero;
    [SerializeField] private Vector3 wallJumpForce = Vector3.zero;
    [SerializeField] private float wallJumpForceModifier = 1;
    [SerializeField] private float wallJumpForceTime = 1;

    [field: SerializeField] public static Vector3 FinalMove { get; set; } = Vector3.zero;

    [Header("Smooth Slope")]
    [SerializeField] private float smoothSlopeDistance = 0.5f;
    [SerializeField] private LayerMask walkableLayers;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private Vector3EventChannelSO playerVelocityChangeEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private VoidEventChannelSO wallJumpEvent;

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO onEdgeDetectedOnHangingEvent;
    [SerializeField] private FloatEventChannelSO onChangePlayerSpeedEvent;
    [SerializeField] private Vector3EventChannelSO onWallBounceEvent;
    [SerializeField] private BoolEventChannelSO canClimbJumpEvent;
    [SerializeField] private BoolEventChannelSO gamePausedEvent;
    //[SerializeField] private BoolEventChannelSO onEdgeDetectedEvent;

    public bool blockMoveRight = false;
    public bool blockMoveLeft = false;
    private bool isMoving = false;

    float lerpTime = 1f;
    float currentLerpTime;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerState = GetComponent<PlayerState>();
        rotateBodyToMoveDir = GetComponentInChildren<RotateBodyToMoveDir>();
        currentMoveSpeed = 0;
    }
    private void OnEnable()
    {   
        onEdgeDetectedOnHangingEvent.OnEventRaised += BlockHangingMoveDirection;
        canClimbJumpEvent.OnEventRaised += SetCanJumpFromClimb;
        onWallBounceEvent.OnEventRaised += SetWallJumpBounce;
    }
    private void OnDisable()
    {
        onEdgeDetectedOnHangingEvent.OnEventRaised -= BlockHangingMoveDirection;
        canClimbJumpEvent.OnEventRaised -= SetCanJumpFromClimb;
        onWallBounceEvent.OnEventRaised -= SetWallJumpBounce;

        jumped = false;
    }

    void FixedUpdate()
    {
        if (moveInput == null)
            return;

        playerVelocityChangeEvent.RaiseEvent(characterController.velocity);

        if(jumped && playerState.CurrentPlayerState == EPlayerState.Vaulting)
        {
            moveDirection.y = -5f;
            jumped = false;
        }


        Vector2 moveVector = moveInput.ReadValue<Vector2>();

        if(playerState.CurrentPlayerState == EPlayerState.Moving && isWalking)
            SetMoveSpeed(walkSpeed, false);
        else if (playerState.CurrentPlayerState == EPlayerState.Crouching)
            SetMoveSpeed(crouchSpeed, false);
        else if(playerState.CurrentPlayerState == EPlayerState.Hanging)
            SetMoveSpeed(hangMoveSpeed, false);
        //else if(moveVector.y < 0 && moveVector.x == 0)
        //    SetMoveSpeed(maxBackwardSpeed, false);
        else
            SetMoveSpeed(maxRunSpeed, false);

        changePlayerSpeedEvent.RaiseEvent(currentMoveSpeed);

        if (moveVector.x < 0 && blockMoveLeft)
            return;
        else if (moveVector.x > 0 && blockMoveRight)
            return;

        // YOU CAN'T HAVE TWO CharacterController.Move() METHODS RUNNING AT THE SAME TIME!

        // Parkour Scripts will take CharacterController.Move() over for a while

        if (playerState.CurrentPlayerState == EPlayerState.Sliding)
        {
            return;
        }
        // Slide Script will take CharacterController.Move() over for a while
        if (playerState.CurrentPlayerState == EPlayerState.WallRunning)
        {
            moveDirection.y = 0;
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Climbing)
        {
            moveDirection.y = 0;
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Vaulting)
        {
            moveDirection.y = -5;
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Rolling)
        {
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Kicking)
        {
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Hanging && characterController.isGrounded)
        {
            moveDirection.y = 0;
            changePlayerStateEvent?.RaiseEvent(EPlayerState.Idle);
        }
        if(playerState.CurrentPlayerState == EPlayerState.Falling)
        {

        }
        if (playerState.CurrentPlayerState == EPlayerState.Ziplining)
        {
            moveDirection.y = 0;
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Dead)
        {
            return;
        }
        HandleMovement(moveVector);
    }
    public void Init(InputActionMap moveInputMap)
    {
        this.moveInput = moveInputMap.FindAction("move");
    }
    public void StopMove()
    {
        isMoving = false;
        currentLerpTime = 0f;
    }

    public void StartMove()
    {
        isMoving = true;
        startSpeed = currentMoveSpeed;
        if (currentMoveSpeed <= startBoost)
        {
            startSpeed = startBoost;
        }
        currentLerpTime = 0f;
    }

    private void SetMoveSpeed(float maxVelocity, bool fromRoll)
    {
        if (isMoving)
        {
            //increment timer once per frame
            currentLerpTime += Time.deltaTime * acceleration;
            if (currentLerpTime > lerpTime)
            {
                currentLerpTime = lerpTime;
            }

            //lerp!
            float perc = currentLerpTime / lerpTime;
            perc = perc * perc * (3f - 2f * perc);

            currentMoveSpeed = Mathf.Clamp(startSpeed + Mathf.Lerp(0, maxVelocity, perc), 0, maxVelocity);
        }
        else if (!isMoving)
        {
            currentLerpTime += Time.deltaTime * deceleration;
            if (currentLerpTime > lerpTime)
            {
                currentLerpTime = lerpTime;
            }
            float perc = currentLerpTime / lerpTime;

            currentMoveSpeed = Mathf.Lerp(currentMoveSpeed, 0, perc);
        }
    }
    private void BlockHangingMoveDirection(float direction)
    {
        Debug.Log("EDGE DETECT BLOCK DIR: " + direction);
        if (direction < 0)
        {
            blockMoveLeft = true;
        }
        else if (direction > 0)
        {
            blockMoveRight = true;
        }
        else if (direction == 0)
        {
            blockMoveRight = false;
            blockMoveLeft = false;
        }
    }
    private void HandleMovement(Vector2 moveVector)
    {
        if (!characterController.enabled)
            return;
        Vector3 hangPos = Vector3.zero;

        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        float oldY = moveDirection.y;

        moveDirection = (forward * moveVector.y + right * moveVector.x) * currentMoveSpeed;

        if (characterController.isGrounded && playerState.CurrentPlayerState != EPlayerState.Vaulting)
        {
            moveDirection.y = jumped ? JumpForce : groundedGravity;

            if (!jumped && playerState.CurrentPlayerState != EPlayerState.Sliding && playerState.CurrentPlayerState != EPlayerState.Crouching)
            {
                if (moveVector == Vector2.zero && playerState.CurrentPlayerState != EPlayerState.Idle && playerState.CurrentPlayerState != EPlayerState.Rolling)
                {
                    changePlayerStateEvent.RaiseEvent(EPlayerState.Idle);
                }
                else if (moveVector != Vector2.zero && playerState.CurrentPlayerState != EPlayerState.Moving && playerState.CurrentPlayerState != EPlayerState.Rolling)
                {
                    changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
                }
            }
            jumped = false;
        }
        else if(playerState.CurrentPlayerState == EPlayerState.Hanging)
        {
            float distance = transform.position.y - ParkourScanner.LedgePoint.y + hangOffset;


            if(Mathf.Abs(distance) < 0.025f)
            {
                Debug.Log("HANGING SPOT STOP: " + distance);
                hangPos.y = 0;
            }
            else if (distance < 0.025f)
            {
                Debug.Log("HANGING SPOT UP: " + distance);
                hangPos.y = 1.5f;
            }
            else if(distance > 0.02f)
            {
                Debug.Log("HANGING SPOT DOWN: " + distance);
                hangPos.y = -1.5f;
            }
            else
            {
                hangPos.y = 0;
                Debug.Log("HANGING SPOT STOP 2: " + distance);
            }

            moveDirection.y = 0;

            //moveDirection.y = oldY + transform.position.y - ParkourScanner.hangingHeight;

            //transform.position = new(transform.position.x, ParkourScanner.hangingHeight, transform.position.z);

            // PELAAJA LEDGE KORJAA
            //moveDirection.y = ParkourScanner.hangingHeight - characterController.height;
        }
        else if(playerState.CurrentPlayerState == EPlayerState.Vaulting)
        {
            moveDirection.y = -5;
        }
        else if (stopGravity)
        {
            moveDirection.y = 0;
            hangPos.y = 0;
        }
        else
        {
            moveDirection.y = oldY - currentGravity * Time.deltaTime;
            hangPos.y = 0;
            jumped = false;
        }
        Vector3 finalMove = moveDirection + wallBounce + hangPos + wallJumpForce;

        if (!characterController.isGrounded && playerState.CurrentPlayerState != EPlayerState.Falling && playerState.CurrentPlayerState != EPlayerState.Rolling && finalMove.y < 0 && playerState.CurrentPlayerState != EPlayerState.Hanging)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Falling);
        }

        Debug.Log("FINAL MOVE: " + finalMove);
        characterController.Move(Tools.SmoothSlope(transform, characterController, playerState.CurrentPlayerState, walkableLayers, smoothSlopeDistance) + finalMove * Time.deltaTime);
        //SmoothSlope();

        //changePlayerSpeedEvent.RaiseEvent(currentMoveSpeed);
    }
    private void SetCanJumpFromClimb(bool canJump)
    {
        canJumpFromClimb = canJump;
    }
    private void SetWallJumpBounce(Vector3 moveForce)
    {
        if (moveForce != Vector3.zero)
            moveDirection.y = 0;

        wallBounce = moveForce;
    }
    public void OnJump(InputAction.CallbackContext context)
    {
        if (!characterController.enabled)
            return;
        if (playerState.CurrentPlayerState == EPlayerState.WallRunning)
            return;
        if (playerState.CurrentPlayerState == EPlayerState.Hanging)
            return;
        if (playerState.CurrentPlayerState == EPlayerState.Vaulting)
            return;


        if (characterController.isGrounded && playerState.CurrentPlayerState != EPlayerState.Climbing)
        {
            jumped = true;
            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
        }
        else if (playerState.CurrentPlayerState == EPlayerState.Climbing && canJumpFromClimb)
        {
            wallJumpEvent.RaiseEvent();
            StartCoroutine(ClimbJumpRoutine());
            jumped = true;
            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
        }
    }

    public IEnumerator ClimbJumpRoutine()
    {
        // TURN ROOT PLAYER OBJECT
        transform.rotation = wallJumpDirection.rotation;
        wallJumpForce = (transform.forward + transform.up * 2) * wallJumpForceModifier;
        float timer = 0f;
        while(timer < wallJumpForceTime)
        {
            if(playerState.CurrentPlayerState == EPlayerState.Moving || playerState.CurrentPlayerState == EPlayerState.Idle)
            {
                wallJumpForce = Vector3.zero;
                yield break;
            }

            timer += Time.deltaTime;
            yield return new WaitForFixedUpdate();
        }
        wallJumpForce = Vector3.zero;

    }
}
