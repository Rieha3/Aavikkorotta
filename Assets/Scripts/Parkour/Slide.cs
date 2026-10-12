using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class Slide : MonoBehaviour
{
    private InputAction crouchInput;
    [SerializeField] private Animator animator;
    private CharacterController characterController;
    [SerializeField] private CapsuleCollider spaceCheckCollider;

    [SerializeField] private float colliderStandCenter;
    [SerializeField] private float colliderStandRadius;
    [SerializeField] private float colliderStandHeight;

    [SerializeField] private float colliderCrouchCenter;
    [SerializeField] private float colliderCrouchRadius;
    [SerializeField] private float colliderCrouchHeight;

    [SerializeField] private float minSpeedForSlide = 4f;
    [SerializeField] private float maxSlideTime = 1.5f;
    [SerializeField] private float slideSpeedDegradeRate = 1.5f;

    [SerializeField] private float forwardRollSpeed = 5.5f;

    private float currentSlideSpeed;
    private float currentSlideTime;


    [SerializeField] private float maxRollTime = 1.5f;
    private float currentRollSpeed;
    private float currentRollTime;

    [SerializeField] private bool landingRollEnabled = false;

    private Vector2 moveInput = Vector2.zero;
    private Vector3 moveDirection = Vector2.zero;
    private EPlayerState playerState = EPlayerState.Idle;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private BoolEventChannelSO lockCameraEvent;

    [SerializeField] private bool canStand = true;
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private float ceilingCheckDistance = 2f;

    // Here be Repeating Code from player controller, Refactor me later

    private void Awake()
    {
        crouchInput = InputSystem.actions["crouch"];
        crouchInput.Enable();
        animator = GetComponentInChildren<Animator>();
    }
    private void OnDestroy()
    {

    }
    private void OnEnable()
    {
        // FIX LIKE THIS EVERYWHERE IN PARKOUR / PLAYER CONTROLLER SCRIPTS
        crouchInput.started += HandleCrouchInput;
        // -----> !!!!!!!!!
        crouchInput.canceled += ctx =>
        {
            landingRollEnabled = false;
            // Player Interrupt slide?
            //StopSlide();
        };

        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }

    private void HandleCrouchInput(InputAction.CallbackContext ctx)
    {
        float currentMoveSpeed = animator.GetFloat("Speed");
        // Magic number. Make walk & run state to check or smth

        if (playerState == EPlayerState.Jumping || playerState == EPlayerState.Falling)
        {
            landingRollEnabled = true;
        }

        if (currentMoveSpeed >= minSpeedForSlide && playerState == EPlayerState.Moving)
        {
            StartSlide();
            return;
        }

        if (playerState == EPlayerState.Moving || playerState == EPlayerState.Idle)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Crouching);
            Crouch();
            return;
        }

        if (!canStand)
            return;

        else if (playerState == EPlayerState.Crouching && currentMoveSpeed > 0)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
            UnCrouch();
        }
        else if (playerState == EPlayerState.Crouching && currentMoveSpeed == 0)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Idle);
            UnCrouch();
        }
        return;
    }

    private void OnDisable()
    {
        crouchInput.started -= HandleCrouchInput;
        crouchInput.canceled -= ctx =>
        {
            StopSlide();
        };

        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
    }
    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        characterController = GetComponent<CharacterController>();
    }
    private void FixedUpdate()
    {
        if(characterController.isGrounded && landingRollEnabled && playerState != EPlayerState.Rolling)
        {
            // ROLL CoLLIDER SIZWE CHANGE
            currentRollTime = 0;
            lockCameraEvent.RaiseEvent(true);
            changePlayerStateEvent.RaiseEvent(EPlayerState.Rolling);
        }

        if(playerState == EPlayerState.Rolling) // Same as slide for now. Combine?? 
        {
            // ANIMATION SHOULD CONTROL DURATION????

            Vector3 finalSlide = transform.forward * Mathf.Clamp(forwardRollSpeed, 0, 999);

            characterController.Move(finalSlide * Time.deltaTime);
            animator.SetFloat("Speed", currentRollSpeed);

            //currentSlideSpeed -= Time.deltaTime * slideSpeedDegradeRate;
            currentRollTime += Time.deltaTime;
            if (currentRollTime > maxRollTime)
            {
                StopSlide();
                lockCameraEvent.RaiseEvent(false);
            }
            changePlayerSpeedEvent.RaiseEvent(currentRollSpeed);
        }

        else if (playerState == EPlayerState.Sliding)
        {
            Vector3 finalSlide = new Vector3(0, -2, 0) + moveDirection * Mathf.Clamp(currentSlideSpeed, 0, 999);

            characterController.Move(finalSlide * Time.deltaTime);
            animator.SetFloat("Speed", currentRollSpeed);

            
            currentSlideSpeed -= Time.deltaTime * slideSpeedDegradeRate;
            currentSlideTime += Time.deltaTime;
            if(currentSlideTime > maxSlideTime)
            {
                StopSlide();
                lockCameraEvent.RaiseEvent(false);
            }
            changePlayerSpeedEvent.RaiseEvent(currentSlideSpeed);
        }

        LayerMask layerMask = LayerMask.GetMask("Wall", "Vault");
        canStand = !CheckCeilingSphere(blockingLayers, ceilingCheckDistance);
    }
    private bool CheckCeilingSphere(LayerMask layerMask, float distance)
    {
        RaycastHit hit;
        Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.up) * distance, Color.mediumSpringGreen);
        if (Physics.SphereCast(transform.position, colliderStandHeight / 4, transform.TransformDirection(Vector3.up), out hit, distance, layerMask))
        {
            return true;
        }
        return false;
    }
    private void Crouch()
    {
        characterController.height = colliderCrouchHeight;
        characterController.center = new Vector3(0, colliderCrouchCenter, 0);
        characterController.radius = colliderCrouchRadius;
    }
    private void UnCrouch()
    {
        characterController.height = colliderStandHeight;
        characterController.center = new Vector3(0, colliderStandCenter, 0);
        characterController.radius = colliderStandRadius;
    }
    private void StartSlide()
    {
        moveInput = InputSystem.actions["move"].ReadValue<Vector2>();
        if (moveInput != Vector2.up)
            return;

        currentSlideTime = 0;
        currentSlideSpeed = animator.GetFloat("Speed");

        characterController.height = colliderCrouchHeight;
        characterController.center = new Vector3(0, colliderCrouchCenter, 0);
        characterController.radius = colliderCrouchRadius;

        Vector3 forward = transform.TransformDirection(Vector3.forward);
        moveDirection = (forward * 1);

        changePlayerStateEvent.RaiseEvent(EPlayerState.Sliding);
    }
    private void StopSlide()
    {
        if(canStand)
        {
            characterController.height = colliderStandHeight;
            characterController.center = new Vector3(0,colliderStandCenter,0);
            characterController.radius = colliderStandRadius;
            changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
        }
        else
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Crouching);
        }
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
    }
}
