using System.Collections;
using Unity.GraphToolkit.Editor;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController), typeof(PlayerState))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float startBoost = 1f;
    [SerializeField] private float startSpeed = 0.2f;
    [SerializeField] private float maxSpeed = 9.0f;
    [SerializeField] private float crouchSpeed = 4.5f;
    [SerializeField] private float acceleration = 1f;
    [SerializeField] private float deceleration = 5f;

    [SerializeField] private float JumpForce = 8.0f;
    [SerializeField] private float targetGravity = 20.0f;
    [SerializeField] private float currentGravity = 20.0f;
    [SerializeField] private float groundedGravity = -2.0f;


    [SerializeField] private bool canJumpFromClimb = false;

    private CharacterController characterController;
    private Animator animator;
    private PlayerState playerState;
    [SerializeField] private RotateBodyToMoveDir rotateBodyToMoveDir;

    private InputAction moveInput;
    private InputAction runInput;
    private InputAction jumpInput;
    private InputAction kickInput;
    private InputAction lookInput;
    private InputActionAsset inputActions;

    private bool jumped = false;
    [SerializeField] private bool stopGravity = false;
    [SerializeField] private float currentMoveSpeed = 0.0f;
    [SerializeField] private Vector3 moveDirection = Vector3.zero;
    [SerializeField] private Vector3 wallBounce = Vector3.zero;

    [field: SerializeField] public static Vector3 FinalMove { get; set; } = Vector3.zero;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private Vector3EventChannelSO playerVelocityChangeEvent;


    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO onEdgeDetectedOnHangingEvent;
    [SerializeField] private FloatEventChannelSO onChangePlayerSpeedEvent;
    [SerializeField] private Vector3EventChannelSO onWallBounceEvent;
    [SerializeField] private BoolEventChannelSO canClimbJumpEvent;
    [SerializeField] private BoolEventChannelSO gamePausedEvent;
    //[SerializeField] private BoolEventChannelSO onEdgeDetectedEvent;

    private bool blockMoveRight = false;
    private bool blockMoveLeft = false;
    private bool blockHorizontalMovement = false;
    private bool isMoving = false;

    float lerpTime = 1f;
    float currentLerpTime;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        playerState = GetComponent<PlayerState>();
        rotateBodyToMoveDir = GetComponentInChildren<RotateBodyToMoveDir>();

        moveInput = InputSystem.actions["move"];
        lookInput = InputSystem.actions["look"];
        runInput = InputSystem.actions["Sprint"];
        jumpInput = InputSystem.actions["jump"];
        kickInput = InputSystem.actions["kick"];


        //Pausing game and quittung leaves inputs disabled!!!
        lookInput.Enable();
        currentMoveSpeed = 0;
    }
    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += UpdateControls;
        onEdgeDetectedOnHangingEvent.OnEventRaised += BlockHangingMoveDirection;
        onChangePlayerSpeedEvent.OnEventRaised += ChangePlayerSpeed;
        gamePausedEvent.OnEventRaised += ToggleInputs;
        canClimbJumpEvent.OnEventRaised += ctx => canJumpFromClimb = ctx;
        //onEdgeDetectedEvent.OnEventRaised += BlockMove;



        onWallBounceEvent.OnEventRaised += ctx =>
        {
            if (ctx != Vector3.zero)
                moveDirection.y = 0;

            wallBounce = ctx;
        };


        // REFACTOR THESE TO AT LEAST THEIR OWN METHODS
        moveInput.started += ctx =>
        {
            Debug.Log("MOVE START");
            isMoving = true;
            startSpeed = currentMoveSpeed;
            if (currentMoveSpeed <= startBoost)
            {
                startSpeed = startBoost;
            }

            currentLerpTime = 0f;
        };
        moveInput.canceled += ctx =>
        {
            Debug.Log("MOVE STOP");
            isMoving = false;
            currentLerpTime = 0f;
        };

        kickInput.performed += ctx =>
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Kicking);
        };

        jumpInput.started += Jumped;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= UpdateControls;
        onEdgeDetectedOnHangingEvent.OnEventRaised -= BlockHangingMoveDirection;
        onChangePlayerSpeedEvent.OnEventRaised -= ChangePlayerSpeed;
        gamePausedEvent.OnEventRaised -= ToggleInputs;
        //onEdgeDetectedEvent.OnEventRaised -= BlockMove;
        onWallBounceEvent.OnEventRaised -= ctx => wallBounce = ctx;
        canClimbJumpEvent.OnEventRaised -= ctx => canJumpFromClimb = ctx;

        moveInput.started -= context =>
        {

        };
        moveInput.canceled -= context =>
        {

        };

        kickInput.performed -= ctx =>
        {

        };

        jumpInput.started -= Jumped;
        jumped = false;
    }

    void FixedUpdate()
    {
        if(Keyboard.current.altKey.wasPressedThisFrame)
            SceneManager.LoadScene("MainMenuScene");

        //if(stopGravity) { return; }
        playerVelocityChangeEvent.RaiseEvent(characterController.velocity);


        if (playerState.CurrentPlayerState == EPlayerState.Crouching)
            SetMoveSpeed(crouchSpeed, false);
        else
            SetMoveSpeed(maxSpeed, false);



        animator.SetFloat("Speed", currentMoveSpeed);


        Vector2 moveVector = moveInput.ReadValue<Vector2>();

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
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Climbing)
        {
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Vaulting)
        {
            return;
        }
        if (playerState.CurrentPlayerState == EPlayerState.Rolling)
        {
            isMoving = true;
            return;
        }

        HandleMovement(moveVector);


        // Experimental. Camera problems
        //if (rotateBodyToMoveDir != null)
        //    rotateBodyToMoveDir.RotateBody(moveVector);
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

            if (playerState.CurrentPlayerState == EPlayerState.Crouching)
                currentMoveSpeed = Mathf.Clamp(startSpeed + Mathf.Lerp(0, maxVelocity, perc), 0, crouchSpeed);
            else
                currentMoveSpeed = Mathf.Clamp(startSpeed + Mathf.Lerp(0, maxVelocity, perc), 0, maxSpeed);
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
    private void BlockMove(bool isBlocked)
    {
        if (isBlocked)
        {
            blockHorizontalMovement = true;
        }
        else
            blockHorizontalMovement = false;
    }
    private void ChangePlayerSpeed(float speed)
    {
        currentMoveSpeed = speed;
        animator.SetFloat("Speed", currentMoveSpeed);
    }
    private void UpdateControls(EPlayerState playerState)
    {
        Debug.Log("Player Controller: playerStateChangedEvent to: " + playerState);
        if (playerState == EPlayerState.Moving || playerState == EPlayerState.Idle)
        {
            moveInput.Enable();
            runInput.Enable();
            jumpInput.Enable();

            stopGravity = false;
            blockMoveRight = false;
            blockMoveLeft = false;
        }
        else if (playerState == EPlayerState.Hanging)
        {
            //moveInput.Disable();
            runInput.Disable();

            stopGravity = true;
        }
        else if (playerState == EPlayerState.Sliding)
        {
            //moveInput.Disable();
            runInput.Disable();
            jumpInput.Disable();
        }
        else if (playerState == EPlayerState.Crouching)
        {
            jumpInput.Disable();
        }
        else if (playerState == EPlayerState.Rolling)
        {
            moveInput.Disable();
            jumpInput.Disable();
        }
        else if (playerState == EPlayerState.WallRunning)
        {
            //stopGravity = true;
        }
        else
        {
            // FAILSAFE ENABLE ALL CONTROLS IF STATE NOT FOUND
            //moveInput.Enable();
            //runInput.Enable();
            //jumpInput.Enable();

            //currentGravity = targetGravity;
            //stopGravity = false;
        }
    }
    private void HandleMovement(Vector2 moveVector)
    {
        if (!characterController.enabled)
            return;
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        float oldY = moveDirection.y;

        moveDirection = (forward * moveVector.y + right * moveVector.x) * currentMoveSpeed;

        if (characterController.isGrounded)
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
        else if (stopGravity)
        {
            moveDirection.y = 0;
        }
        else
        {
            moveDirection.y = oldY - currentGravity * Time.deltaTime;
            jumped = false;
        }
        Vector3 finalMove = moveDirection + wallBounce;


        if (!characterController.isGrounded && playerState.CurrentPlayerState != EPlayerState.Falling && playerState.CurrentPlayerState != EPlayerState.Rolling && finalMove.y < 0)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Falling);
        }

        characterController.Move(finalMove * Time.deltaTime);
    }

    private void Jumped(InputAction.CallbackContext context)
    {
        if (!characterController.enabled)
            return;

        if (characterController.isGrounded && playerState.CurrentPlayerState != EPlayerState.Climbing)
        {
            Debug.Log("JUMPED FROM GROUND");
            jumped = true;

            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
        }
        else if (playerState.CurrentPlayerState == EPlayerState.Climbing && canJumpFromClimb)
        {
            Debug.Log("JUMPED FROM CLIMB");
            jumped = true;

            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
        }
    }
    private void ToggleInputs(bool isPaused)
    {
        if(isPaused)
        {
            moveInput.Disable();
            lookInput.Disable();
            jumpInput.Disable();
            
        }
        else if(!isPaused)
        {
            moveInput.Enable();
            lookInput.Enable();
            jumpInput.Enable();
        }
    }
}

