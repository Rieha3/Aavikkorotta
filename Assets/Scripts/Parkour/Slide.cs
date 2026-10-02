using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class Slide : MonoBehaviour
{
    private InputAction crouchInput;
    private Animator animator;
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
    private float currentSlideSpeed;
    private float currentSlideTime;

    private Vector2 moveInput = Vector2.zero;
    private Vector3 moveDirection = Vector2.zero;
    private EPlayerState playerState = EPlayerState.Idle;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;

    [SerializeField] private bool canStand = true;
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private float ceilingCheckDistance = 2f;


    // Here be Repeating Code from player controller, Refactor me later

    private void OnEnable()
    {
        crouchInput = InputSystem.actions["crouch"];

        crouchInput.started += ctx =>
        {

            float currentMoveSpeed = animator.GetFloat("Speed");
            // Magic number. Make walk & run state to check or smth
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
        };
        crouchInput.canceled += ctx =>
        {
            // Player Interrupt slide?
            //StopSlide();
        };

        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }
    private void OnDisable()
    {
        crouchInput.started -= ctx =>
        {
            StartSlide();
        };
        crouchInput.canceled -= ctx =>
        {
            //StopSlide();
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
        if (playerState == EPlayerState.Sliding)
        {
            Vector3 finalSlide = moveDirection * Mathf.Clamp(currentSlideSpeed, 0, 999);

            characterController.Move(finalSlide * Time.deltaTime);
            animator.SetFloat("Speed", currentSlideSpeed);

            currentSlideSpeed -= Time.deltaTime * slideSpeedDegradeRate;
            currentSlideTime += Time.deltaTime;
            if(currentSlideTime > maxSlideTime)
            {
                StopSlide();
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
