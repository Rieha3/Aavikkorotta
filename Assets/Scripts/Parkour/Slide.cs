using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Slide : MonoBehaviour, IPlayerInput
{
    private CharacterController characterController;
    private InputAction moveInput;

    [SerializeField] private float colliderStandCenter;
    [SerializeField] private float colliderStandRadius;
    [SerializeField] private float colliderStandHeight;

    [SerializeField] private float colliderCrouchCenter;
    [SerializeField] private float colliderCrouchRadius;
    [SerializeField] private float colliderCrouchHeight;

    [SerializeField] private float minSpeedForSlide = 4f;
    [SerializeField] private float maxSlideTime = 1.5f;
    [SerializeField] private float slideSpeedDegradeRate = 1.5f;
    [SerializeField, Range(0f, 1f)] private float minForwardInputForSlide = 0.71f;

    [SerializeField] private float forwardRollSpeed = 5.5f;

    private float currentSlideSpeed;
    private float currentSlideTime;


    [SerializeField] private float maxRollTime = 1.5f;
    private float currentRollSpeed;
    private float currentRollTime;


    [SerializeField] private float landingrollFallDamageThresholdModifier = 10;
    [SerializeField] private bool landingRollEnabled = false;

    private Vector3 moveDirection = Vector2.zero;
    private EPlayerState playerState = EPlayerState.Idle;

    [Header("Smooth Slope")]
    [SerializeField] private float smoothSlopeDistance = 0.5f;
    [SerializeField] private LayerMask walkableLayers;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;



    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private BoolEventChannelSO lockCameraEvent;
    [SerializeField] private BoolEventChannelSO fallDamageEvent;

    [SerializeField] private bool canStand = true;
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private float ceilingCheckDistance = 2f;

    // Here be Repeating Code from player controller, Refactor me later

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }

    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
    }
    void Start()
    {
        characterController = GetComponent<CharacterController>();
    }
    private void Update()
    {
        if (playerState == EPlayerState.Rolling)
        {
            if (characterController.isGrounded)
            {
                //fallDamageEvent.RaiseEvent(true);
            }
        }
        else if(playerState == EPlayerState.Falling)
        {
            if (characterController.isGrounded)
            {
                //fallDamageEvent.RaiseEvent(false);
            }
        }
    }
    private void FixedUpdate()
    {
        if (!characterController.enabled)
            return;

        if(characterController.isGrounded && landingRollEnabled && playerState != EPlayerState.Rolling)
        {
            currentRollTime = 0;
            lockCameraEvent.RaiseEvent(true);
            SetCrouchColliderSize();
            changePlayerStateEvent.RaiseEvent(EPlayerState.Rolling);
            fallDamageEvent.RaiseEvent(true);
        }
        else if(characterController.isGrounded && !landingRollEnabled && playerState == EPlayerState.Falling)
        {
            fallDamageEvent.RaiseEvent(false);
        }

        if(playerState == EPlayerState.Rolling) // Same as slide for now. Combine?? 
        {
            // ANIMATION SHOULD CONTROL DURATION????

            // new Vector3(0, -2, 0) is slight gravity so CharacterController sets "isGrounded"
            Vector3 finalRoll = new Vector3(0, -2, 0) + transform.forward * Mathf.Clamp(forwardRollSpeed, 0, 999);

            characterController.Move(Tools.SmoothSlope(transform, characterController, playerState, walkableLayers, smoothSlopeDistance) + finalRoll * Time.deltaTime);

            //currentSlideSpeed -= Time.deltaTime * slideSpeedDegradeRate;
            currentRollTime += Time.deltaTime;
            if (currentRollTime > maxRollTime)
            {
                TryStandUp();
                lockCameraEvent.RaiseEvent(false);
            }
            changePlayerSpeedEvent.RaiseEvent(currentRollSpeed);
        }
        else if (playerState == EPlayerState.Sliding)
        {
            // new Vector3(0, -2, 0) is slight gravity so CharacterController sets "isGrounded"
            Vector3 finalSlide = new Vector3(0, -2, 0) + moveDirection * Mathf.Clamp(currentSlideSpeed, 0, 999) + Tools.SmoothSlope(transform, characterController, playerState, walkableLayers, smoothSlopeDistance);

            characterController.Move(Tools.SmoothSlope(transform, characterController, playerState, walkableLayers, smoothSlopeDistance) + finalSlide * Time.deltaTime);
            
            currentSlideSpeed -= Time.deltaTime * slideSpeedDegradeRate;
            currentSlideTime += Time.deltaTime;
            if(currentSlideTime > maxSlideTime)
            {
                TryStandUp();
                lockCameraEvent.RaiseEvent(false);
            }
            changePlayerSpeedEvent.RaiseEvent(currentSlideSpeed);
        }
        canStand = !CheckCeilingSphere(blockingLayers, ceilingCheckDistance);
    }
    public void Init(InputActionMap moveInputMap)
    {
        this.moveInput = moveInputMap.FindAction("move");
    }
    public void HandleCrouchInput()
    {
        float currentMoveSpeed = characterController.velocity.magnitude;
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
            SetCrouchColliderSize();
            return;
        }

        if (!canStand)
            return;

        else if (playerState == EPlayerState.Crouching && currentMoveSpeed > 0)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
            SetStandingColliderSize();
        }
        else if (playerState == EPlayerState.Crouching && currentMoveSpeed == 0)
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Idle);
            SetStandingColliderSize();
        }
        return;
    }
    private bool CheckCeilingSphere(LayerMask layerMask, float distance)
    {
        RaycastHit hit;
        Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.up) * distance, Color.mediumSpringGreen);
        if (Physics.SphereCast(transform.position, colliderStandHeight / 4, transform.TransformDirection(Vector3.up), out hit, distance, layerMask))
        {
            Debug.Log("Can't stand");
            return true;
        }
        return false;
    }
    private void SetCrouchColliderSize()
    {
        characterController.height = colliderCrouchHeight;
        characterController.center = new Vector3(0, colliderCrouchCenter, 0);
        characterController.radius = colliderCrouchRadius;
    }
    private void SetStandingColliderSize()
    {
        characterController.height = colliderStandHeight;
        characterController.center = new Vector3(0, colliderStandCenter, 0);
        characterController.radius = colliderStandRadius;
    }
    private void StartSlide()
    {
        // Stick is never exactly (0,1), so accept "mostly forward".
        // 0.75 keeps keyboard diagonals (W+A = 0.707) out, like before.
        if (moveInput.ReadValue<Vector2>().y < minForwardInputForSlide)
            return;

        currentSlideTime = 0;
        currentSlideSpeed = characterController.velocity.magnitude;

        SetCrouchColliderSize();

        Vector3 forward = transform.TransformDirection(Vector3.forward);
        moveDirection = (forward * 1);

        changePlayerStateEvent.RaiseEvent(EPlayerState.Sliding);
    }
    private void TryStandUp()
    {
        if(canStand)
        {
            SetStandingColliderSize();
            changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
        }
        else
        {
            changePlayerStateEvent.RaiseEvent(EPlayerState.Crouching);
        }
        landingRollEnabled = false;
    }
    public void ResetLandingRoll()
    {
        landingRollEnabled = false;
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
    }
}
