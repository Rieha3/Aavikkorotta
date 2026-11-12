using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class AnimationConroller : MonoBehaviour
{
    private Animator animator;
    private CharacterController characterController;


    private static readonly int SpeedHash = Animator.StringToHash("Speed"); 

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private Vector3EventChannelSO playerVelocityChangedEvent;

    [Header("Broadcast Events")]
    [SerializeField] private FloatEventChannelSO setKickDurationEvent;

    [Header("Animator Parameters")]

    [SerializeField] private bool _isDead = false;

    public bool IsDead
    {
        get
        {
            return _isDead;
        }
        set
        {
            if (_isDead != value)
            {
                _isDead = value;
                animator.SetBool("isDead", value);
            }
        }
    }
    [SerializeField] private bool _isWallrunning = false;
    public bool IsWallrunning
    {
        get
        {
            return _isWallrunning;
        }
        set
        {
            if (_isWallrunning != value)
            {
                _isWallrunning = value;
                animator.SetBool("isWallrunning", value);
            }
        }
    }

    [SerializeField] private bool _isJumping = false;
    public bool IsJumping
    {
        get
        {
            return _isJumping;
        }
        set
        {
            if (_isJumping != value)
            {
                _isJumping = value;
                animator.SetBool("isJumping", value);
            }
        }
    }
    [SerializeField] private bool _isClimbing = false;
    public bool IsClimbing
    {
        get
        {
            return _isClimbing;
        }
        set
        {
            if (_isClimbing != value)
            {
                _isClimbing = value;
                animator.SetBool("isClimbing", value);
            }
        }
    }
    [SerializeField] private bool _isSliding = false;
    public bool IsSliding
    {
        get
        {
            return _isSliding;
        }
        set
        {
            if (_isSliding != value)
            {
                _isSliding = value;
                animator.SetBool("isSliding", value);
            }
        }
    }

    [SerializeField] private bool _isHanging = false;
    public bool IsHanging
    {
        get
        {
            return _isHanging;
        }
        set
        {
            if (_isHanging != value)
            {
                _isHanging = value;
                animator.SetBool("isHanging", value);
            }
        }
    }
    [SerializeField] private bool _isCrouching = false;
    public bool IsCrouching
    {
        get
        {
            return _isCrouching;
        }
        set
        {
            if (_isCrouching != value)
            {
                _isCrouching = value;
                animator.SetBool("isCrouching", value);
            }
        }
    }

    [SerializeField] private bool _isMoving = false;
    public bool IsMoving
    {
        get
        {
            return _isMoving;
        }
        set
        {
            if (_isMoving != value)
            {
                _isMoving = value;
                animator.SetBool("isMoving", value);
            }
        }
    }
    [SerializeField] private bool _isIdling = false;
    public bool IsIdling
    {
        get
        {
            return _isIdling;
        }
        set
        {
            if (_isIdling != value)
            {
                _isIdling = value;
                animator.SetBool("isIdling", value);
            }
        }
    }
    [SerializeField] private bool _isVaulting = false;
    public bool IsVaulting
    {
        get
        {
            return _isVaulting;
        }
        set
        {
            if (_isVaulting != value)
            {
                _isVaulting = value;
                animator.SetBool("isVaulting", value);
            }
        }
    }
    [SerializeField] private bool _isKicking = false;
    public bool IsKicking
    {
        get
        {
            return _isKicking;
        }
        set
        {
            if( _isKicking == true)
                animator.SetTrigger("isKicking");
        }
    }
    [SerializeField] private bool _isRolling = false;
    public bool IsRolling
    {
        get
        {
            return _isRolling;
        }
        set
        {
            if (_isRolling != value)
            {
                _isRolling = value;
                animator.SetBool("isRolling", value);
            }
        }
    }
    [SerializeField] private bool _isFalling = false;
    public bool IsFalling
    {
        get
        {
            return _isFalling;
        }
        set
        {
            _isFalling = value;
            animator.SetBool("isFalling", value);
        }
    }
    private InputAction moveInput;
    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += ChangeAnimationState;
        changePlayerSpeedEvent.OnEventRaised += SetAnimatorSpeed;

        //playerVelocityChangedEvent.OnEventRaised += SetAnimatorSpeed;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= ChangeAnimationState;
        changePlayerSpeedEvent.OnEventRaised -= SetAnimatorSpeed;
        //playerVelocityChangedEvent.OnEventRaised -= SetAnimatorSpeed;
    }
    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        characterController = transform.root.GetComponent<CharacterController>();
    }
    private void Start()
    {
        moveInput = InputSystem.actions["move"];
    }
    private void FixedUpdate()
    {
        Vector2 moveDir = moveInput.ReadValue<Vector2>();
        animator.SetFloat("xDir", moveDir.x);
        animator.SetFloat("yDir", moveDir.y);
    }
    private void ChangeAnimationState(EPlayerState playerState)
    {
        switch(playerState)
        {
            case EPlayerState.Jumping:
                ResetStates();
                IsJumping = true;
                animator.Play("Jumping");
                break;
            case EPlayerState.Falling:
                ResetStates();
                IsFalling = true; 
                animator.Play("Falling");
                break;
            case EPlayerState.Climbing:
                ResetStates();
                IsClimbing = true;
                animator.Play("ClimbIdle");
                break;
            case EPlayerState.WallRunning:
                ResetStates();
                PlayWallrunAnimation();
                IsWallrunning = true;
                break;
            case EPlayerState.Sliding:
                ResetStates();
                IsSliding = true;
                animator.Play("SlideStart");
                break;
            case EPlayerState.Hanging:
                ResetStates();
                IsHanging = true;
                break;
            case EPlayerState.Crouching:
                ResetStates();
                IsCrouching = true;
                break;
            case EPlayerState.Moving:
                ResetStates();
                IsMoving = true;
                break;
            case EPlayerState.Idle:
                ResetStates();
                IsIdling = true;
                break;
            case EPlayerState.Vaulting:
                ResetStates();
                IsVaulting = true;
                animator.Play("Vault");
                break;
            case EPlayerState.Kicking:
                ResetStates();
                IsKicking = true;
                animator.Play("Kicking");
                setKickDurationEvent.RaiseEvent(animator.GetCurrentAnimatorStateInfo(0).length);

                break;
            case EPlayerState.Rolling:
                ResetStates();
                IsRolling = true;
                animator.Play("Roll");
                break;

        }
    }
    private void ResetStates()
    {

        animator.ResetTrigger("isKicking");
        animator.ResetTrigger("isRolling");

        IsIdling = false;
        IsMoving = false;
        IsJumping = false;
        IsFalling = false;
        IsRolling = false;
        IsCrouching = false;
        IsSliding = false;
        IsKicking = false;
        IsClimbing = false;
        IsHanging = false;
        IsVaulting = false;
        IsWallrunning = false;
    }
    private void PlayWallrunAnimation()
    {
        if(ParkourScanner.WallRunLeftDetected)
        {
            animator.Play("WallRunLeft");
        }
        else if(ParkourScanner.WallRunRightDetected)
        {
            animator.Play("WallRunRight");
        }
    }
    private void SetAnimatorSpeed(float speed)
    {
        animator.SetFloat(SpeedHash, speed);
    }
    private void SetAnimatorSpeed(Vector3 velocity)
    {
        Vector3 horVelocity = new Vector3(velocity.x, 0, velocity.z);
        animator.SetFloat(SpeedHash, horVelocity.magnitude);
    }
}
