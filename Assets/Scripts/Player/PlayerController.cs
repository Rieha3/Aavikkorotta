using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 5.5f;
    [SerializeField] private float runSpeed = 9.0f;

    [SerializeField] private float JumpForce = 8.0f;
    [SerializeField] private float targetGravity = 20.0f;
    [SerializeField] private float currentGravity = 20.0f;
    [SerializeField] private float groundedGravity = -2.0f;

    private CharacterController characterController;
    private Animator animator;

    private InputAction moveInput;
    private InputAction runInput;
    private InputAction jumpInput;

    private bool jumped = false;
    [SerializeField] private bool stopGravity = false;

    private float currentMoveSpeed = 0.0f;
    private Vector3 moveDirection = Vector3.zero;

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO onEdgeDetectedOnHangingEvent;


    private bool blockMoveRight = false;
    private bool blockMoveLeft = false;


    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += UpdateControls;
        onEdgeDetectedOnHangingEvent.OnEventRaised += BlockHangingMoveDirection;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= UpdateControls;
        onEdgeDetectedOnHangingEvent.OnEventRaised -= BlockHangingMoveDirection;
    }
    private void BlockHangingMoveDirection(float direction)
    {
        if(direction < 0)
        {
            blockMoveLeft = true;
        }
        else if(direction > 0)
        {
            blockMoveRight = true;
        }
        else if( direction == 0)
        {
            blockMoveRight = false;
            blockMoveLeft = false;
        }
    }
    private void UpdateControls(EPlayerState playerState)
    {
        Debug.Log("Player Controller: playerStateChangedEvent" + playerState);
        if(playerState == EPlayerState.Moving)
        {
            moveInput.Enable();
            runInput.Enable();
            jumpInput.Enable();

            stopGravity = false;
            blockMoveRight = false;
            blockMoveLeft = false;
        }
        else if(playerState == EPlayerState.Hanging)
        {
            //moveInput.Disable();
            runInput.Disable();

            stopGravity = true;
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

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        moveInput = InputSystem.actions["move"];
        runInput = InputSystem.actions["Sprint"];
        jumpInput = InputSystem.actions["jump"];
        jumpInput.started += Jumped;

        currentMoveSpeed = walkSpeed;
    }

    private void OnDestroy()
    {
        jumpInput.started -= Jumped;
    }

    void FixedUpdate()
    {
        //if(stopGravity) { return; }

        Vector2 moveVector = moveInput.ReadValue<Vector2>();

        if (moveVector.x < 0 && blockMoveLeft)
            return;
        else if (moveVector.x > 0 && blockMoveRight)
            return;

        currentMoveSpeed = runInput.IsPressed() ? runSpeed : walkSpeed;
        if (moveVector == Vector2.zero)
            currentMoveSpeed = 0;

        animator.SetFloat("Speed", currentMoveSpeed);
        HandleMovement(moveVector);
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
            jumped = false;
        }
        else if(stopGravity)
        {
            moveDirection.y = 0;
        }
        else
        {
            moveDirection.y = oldY - currentGravity * Time.deltaTime;
            jumped = false;
        }
        characterController.Move(moveDirection * Time.deltaTime);
    }

    private void Jumped(InputAction.CallbackContext context)
    {
        if (!characterController.enabled)
            return;

        if (characterController.isGrounded)
        {
            jumped = true;
        }
    }
}