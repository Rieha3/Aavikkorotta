using System;
using UnityEngine;
using UnityEngine.InputSystem;


public enum RayDirection
{
    None = 0,
    Left = -1,
    Right = 1
}

public class WallRun : MonoBehaviour
{
    private CharacterController characterController;

    private InputAction moveInput;
    private InputAction jumpInput;

    private Vector3 wallBounceVector;

    [SerializeField] private float wallCheckRayLength = 1f;
    [SerializeField] private LayerMask wallRunLayerMask;


    [Header("Wallrunning")]
    [SerializeField] private float wallRunSpeed;
    [SerializeField] private float wallRunJumpForceHorizontal;
    [SerializeField] private float wallRunJumpForceVertical;
    [SerializeField] private float wallRunJumpForceForward;
    [SerializeField] private float wallRunJumpTime = 1f;

    [SerializeField] private float wallRunHeightBoostRate;
    [SerializeField] private float wallRunHeightDegradeRate;
    [SerializeField] private float wallRunTimer;
    [SerializeField] private float wallRunMaxTime;
    [SerializeField] private int wallRunComboCurrent = 1;
    [SerializeField] private int wallRunComboMax = 2;

    [SerializeField] private bool canWallRun = true;
    [SerializeField] private bool canWallRunLeft = true;
    [SerializeField] private bool canWallRunRight = true;

    [SerializeField] private bool wallRunRight = true;
    [SerializeField] private bool wallRunLeft = true;

    private RaycastHit rightHit;
    private RaycastHit leftHit;

    private bool isBouncingFromWall = false;

    private float wallBounceLerpTime = 0;
    private float wallBounceLerpMaxTime =  1f;

    float lerpTime = 1f;
    float currentLerpTime;
    float perc = 0.5f;

    [SerializeField] private EPlayerState playerState;

    //[Header("Listen Events")]
    //[SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO tiltCameraEvent;
    [SerializeField] private Vector3EventChannelSO wallBounceEvent;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private void OnEnable()
    {
        moveInput = InputSystem.actions["move"];
        jumpInput = InputSystem.actions["jump"];

        jumpInput.performed += Jumped;
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }
    private void OnDisable()
    {
        jumpInput.performed -= Jumped;
        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
    }
    private void Start()
    {
        characterController = GetComponent<CharacterController>();
    }
    private void FixedUpdate()
    {
        if(playerState == EPlayerState.WallRunning)
        {
            CheckWallRun(RayDirection.Right);
            CheckWallRun(RayDirection.Left);
            if (!wallRunLeft && !wallRunRight)
            {
                StopWallRun();
                return;
            }
            Wallrunning();
        }
        if(isBouncingFromWall)
        {
            wallBounceLerpTime += Time.deltaTime * wallRunJumpTime;
            if(wallBounceLerpTime > wallBounceLerpMaxTime || characterController.isGrounded)
            {
                wallBounceLerpTime = wallBounceLerpMaxTime;
                isBouncingFromWall = false;
                wallBounceEvent.RaiseEvent(Vector3.zero);
            }
            //characterController.Move(wallBounceVector * Time.deltaTime);
            //if(playerState == EPlayerState.Jumping)
            //    characterController.Move(wallBounceVector * Time.deltaTime);
        }
    }

    private void Jumped(InputAction.CallbackContext ctx)
    {
        CheckWallRun(RayDirection.Right);
        CheckWallRun(RayDirection.Left);

        if (wallRunLeft && playerState != EPlayerState.WallRunning || wallRunRight && playerState != EPlayerState.WallRunning)
        {
            StartWallRun();
        }
        else if(playerState == EPlayerState.WallRunning)
        {
            Vector3 wallNormal = wallRunRight ? rightHit.normal : leftHit.normal;
            if (wallRunLeft)
            {
                wallBounceVector = wallNormal * wallRunJumpForceHorizontal + Vector3.up * wallRunJumpForceVertical; // + Vector3.forward * wallRunJumpForceForward;
                wallBounceVector += transform.forward * wallRunJumpForceForward;

            }
            else if(wallRunRight)
            {
                wallBounceVector = wallNormal * wallRunJumpForceHorizontal + Vector3.up * wallRunJumpForceVertical;
                wallBounceVector += transform.forward * wallRunJumpForceForward;
            }
            else
            {
                wallBounceVector = Vector3.zero;
            }
            wallBounceLerpTime = 0;

            wallBounceEvent.RaiseEvent(wallBounceVector);
            isBouncingFromWall = true;

            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
            StopWallRun();
        }
    }
    private void StartWallRun()
    {
        if (!canWallRun)
            return;

        if (wallRunLeft && !canWallRunLeft)
            return;
        if (wallRunRight && !canWallRunRight)
            return;

        perc = 0;
        currentLerpTime = 0f;
        wallRunTimer = 0;
        changePlayerStateEvent.RaiseEvent(EPlayerState.WallRunning);

        Vector3 wallNormal = wallRunRight ? rightHit.normal : leftHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, Vector3.up);

        // FIX REFERENCE! DEPENDENCY INJECTION?
        PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
        if (playerLook != null)
        {
            if(wallRunLeft)
                playerLook.SetLookDirection(wallForward);
            else if(wallRunRight)
                playerLook.SetLookDirection(-wallForward);
        }

        // MAGIC NUMBERS!! -1 means left, 1 means right, 0 means reset to normal
        if (wallRunLeft)
            tiltCameraEvent.RaiseEvent(-1);
        else if (wallRunRight)
            tiltCameraEvent.RaiseEvent(1);

        if (wallRunComboCurrent >= wallRunComboMax)
            canWallRun = false;
        else
            wallRunComboCurrent++;
    }
    private void StopWallRun()
    {
        Debug.Log("StopWallRun State: " + playerState + "Raised");

        if(playerState != EPlayerState.Jumping)
            changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);

        if(wallRunRight)
        {
            canWallRunRight = false;
            canWallRunLeft = true;
        }
        else if(wallRunLeft)
        {
            canWallRunLeft = false;
            canWallRunRight = true;
        }
        wallRunLeft = false;
        wallRunRight = false;
        wallRunTimer = 0;

        // FIX REFERENCE! DEPENDENCY INJECTION?
        PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
        playerLook.ResetLookDirection();

        tiltCameraEvent.RaiseEvent(0);
    }
    public float SmoothProgress(float progress)
    {
        progress = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, progress);
        progress = Mathf.Sin(progress);
        progress = (progress / 2f) + .5f;
        return progress;
    }
    private void Wallrunning()
    {
        float heightBoost = 0;
        wallRunTimer += Time.deltaTime;

        if (wallRunTimer > wallRunMaxTime)
            StopWallRun();

        currentLerpTime += Time.deltaTime / wallRunMaxTime;

        perc = currentLerpTime / wallRunMaxTime;
        perc = SmoothProgress(perc);

        heightBoost = Mathf.Lerp(wallRunHeightBoostRate, -wallRunHeightDegradeRate, perc);

        Vector3 yMove = new Vector3(0, heightBoost, 0);
        Vector3 wallNormal = wallRunRight ? rightHit.normal : leftHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, transform.TransformDirection(Vector3.up));
        Vector3 finalMove = wallForward * wallRunSpeed;

        if(wallRunLeft)
            characterController.Move((finalMove + yMove) * Time.deltaTime);
        else if(wallRunRight)
            characterController.Move((-finalMove + yMove) * Time.deltaTime);


    }
    private bool CheckWallRun(RayDirection rayDirection)
    {
        RaycastHit hit;
        if(rayDirection == RayDirection.Right)
        {
            Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.right) * wallCheckRayLength, Color.mediumSpringGreen);
            if (Physics.Raycast(transform.position, transform.TransformDirection(Vector3.right), out hit, wallCheckRayLength, wallRunLayerMask))
            {
                wallRunRight = true;
                rightHit = hit;
                return true;
            }
            wallRunRight = false;
            return false;
        }
        else if (rayDirection == RayDirection.Left)
        {
            Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.left) * wallCheckRayLength, Color.mediumSpringGreen);
            if (Physics.Raycast(transform.position, transform.TransformDirection(Vector3.left), out hit, wallCheckRayLength, wallRunLayerMask))
            {
                wallRunLeft = true;
                leftHit = hit;
                return true;
            }
            wallRunLeft = false;
            return false;
        }
        else
        {
            wallRunLeft = false;
            wallRunRight = false;
            Debug.LogWarning("No WallRun direction!");
            return false;
        }
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
        if(playerState == EPlayerState.Moving || playerState == EPlayerState.Idle)
        {
            wallRunComboCurrent = 1;
            canWallRun = true;
            canWallRunLeft = true;
            canWallRunRight = true;

        }
    }
}
