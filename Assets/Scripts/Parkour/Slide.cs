using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class Slide : MonoBehaviour
{
    private InputAction crouchInput;
    private Animator animator;
    private CharacterController characterController;

    [SerializeField] private float colliderStandCenter;
    [SerializeField] private float colliderStandRadius;
    [SerializeField] private float colliderStandHeight;

    [SerializeField] private float colliderCrouchCenter;
    [SerializeField] private float colliderCrouchRadius;
    [SerializeField] private float colliderCrouchHeight;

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


    // Here be Repeating Code from player controller, Refactor me later

    private void OnEnable()
    {
        crouchInput = InputSystem.actions["crouch"];

        crouchInput.started += ctx =>
        {
            // Magic number. Make walk & run state to check or smth
            if (animator.GetFloat("Speed") > 5.5f && playerState == EPlayerState.Moving)
            {
                StartSlide();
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
        characterController.height = colliderStandHeight;
        characterController.center = new Vector3(0,colliderStandCenter,0);
        characterController.radius = colliderStandRadius;
        changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
    }
}
