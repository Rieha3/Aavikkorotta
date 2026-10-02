using Unity.VisualScripting;
using UnityEngine;

public class AnimationConroller : MonoBehaviour
{
    private Animator animator;
    private CharacterController characterController;


    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;


    [Header("Animator Parameters")]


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
            animator.SetTrigger("isKicking");
        }
    }

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += ChangeAnimationState;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= ChangeAnimationState;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        characterController = GetComponent<CharacterController>();
    }

    private void FixedUpdate()
    {

    }


    private void ChangeAnimationState(EPlayerState playerState)
    {
        switch(playerState)
        {
            case EPlayerState.Jumping:
                IsJumping = true;
                break;
            case EPlayerState.Falling:
                IsHanging = false;
                IsClimbing = false;
                IsJumping = false;
                break;
            case EPlayerState.Climbing:
                IsHanging = false;
                IsJumping = false;
                IsClimbing = true;
                break;
            case EPlayerState.WallRunning:
                IsWallrunning = true;
                IsClimbing = false;
                IsHanging = false;
                IsJumping = false;
                break;
            case EPlayerState.Sliding:
                IsSliding = true;
                IsCrouching = false;
                IsWallrunning = false;
                break;
            case EPlayerState.Hanging:
                IsHanging = true;
                break;
            case EPlayerState.Crouching:
                IsCrouching = true;
                break;
            case EPlayerState.Moving:
                IsMoving = true;
                IsSliding = false;
                IsVaulting = false;
                break;
            case EPlayerState.Idle:
                IsMoving = false;
                IsCrouching = false;
                IsVaulting = false;
                break;
            case EPlayerState.Vaulting:
                IsVaulting = true;
                break;
            case EPlayerState.Kicking:
                animator.SetTrigger("isKicking");
                IsMoving = false;
                break;

        }
    }
}
