using System;
using UnityEngine;
using UnityEngine.InputSystem;


public enum RayDirection
{
    None = 0,
    Left = -1,
    Right = 1
}
[RequireComponent(typeof(CharacterController))]
public class WallRun : MonoBehaviour
{
    private CharacterController characterController;
    private ParkourScanner ParkourScanner;
    private Vector3 wallBounceVector;

    [SerializeField] private float wallCheckRayLength = 1f;
    [SerializeField] private LayerMask wallRunLayerMask;


    [Header("Wallrunning")]
    [SerializeField] private float wallRunSpeed;
    [SerializeField] private float wallRunMinSpeedRequired;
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
    [field: SerializeField] public bool CanWallRunLeft { get; private set; }
    [field: SerializeField] public bool CanWallRunRight { get; private set; }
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
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
    }
    private void Start()
    {
        ParkourScanner = GetComponent<ParkourScanner>();
        characterController = GetComponent<CharacterController>();
    }
    private void FixedUpdate()
    {
        if (playerState == EPlayerState.WallRunning)
        {


            if (!ParkourScanner.WallRunLeftDetected && !ParkourScanner.WallRunRightDetected)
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

    public void OnJump(InputAction.CallbackContext ctx)
    {
        //CheckWallRun(RayDirection.Right);
        //CheckWallRun(RayDirection.Left);

        if (ParkourScanner.WallRunLeftDetected && playerState != EPlayerState.WallRunning || ParkourScanner.WallRunRightDetected && playerState != EPlayerState.WallRunning)
        {
            Vector3 horVelocity = new Vector3(characterController.velocity.x, 0, characterController.velocity.z);
            if (horVelocity.magnitude >= wallRunMinSpeedRequired)
                StartWallRun();
            else
                Debug.Log("Not enough speed for wallrun! Needed: " + wallRunMinSpeedRequired + " Current: " + horVelocity.magnitude);
        }
        else if(playerState == EPlayerState.WallRunning)
        {
            Vector3 wallNormal = ParkourScanner.WallRunRightDetected ? ParkourScanner.RightWallrunHit.normal : ParkourScanner.LeftWallrunHit.normal;
            if (ParkourScanner.WallRunLeftDetected)
            {
                wallBounceVector = wallNormal * wallRunJumpForceHorizontal + Vector3.up * wallRunJumpForceVertical; // + Vector3.forward * wallRunJumpForceForward;
                wallBounceVector += transform.forward * wallRunJumpForceForward;

            }
            else if(ParkourScanner.WallRunRightDetected)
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

            if (ParkourScanner.WallRunLeftDetected)
                CanWallRunLeft = false;
            else if (ParkourScanner.WallRunRightDetected)
                CanWallRunRight = false;

            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
            StopWallRun();
        }
    }
    private void StartWallRun()
    {
        if (!canWallRun)
            return;

        if (ParkourScanner.WallRunLeftDetected && !CanWallRunLeft)
            return;
        if (ParkourScanner.WallRunRightDetected && !CanWallRunRight)
            return;

        perc = 0;
        currentLerpTime = 0f;
        wallRunTimer = 0;
        changePlayerStateEvent.RaiseEvent(EPlayerState.WallRunning);

        Vector3 wallNormal = ParkourScanner.WallRunRightDetected ? ParkourScanner.RightWallrunHit.normal : ParkourScanner.LeftWallrunHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, Vector3.up);

        // FIX REFERENCE! DEPENDENCY INJECTION?
        PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
        if (playerLook != null)
        {
            if(ParkourScanner.WallRunLeftDetected)
                playerLook.SetLookDirection(wallForward);
            else if(ParkourScanner.WallRunRightDetected)
                playerLook.SetLookDirection(-wallForward);
        }

        // MAGIC NUMBERS!! -1 means left, 1 means right, 0 means reset to normal
        if (ParkourScanner.WallRunLeftDetected)
            tiltCameraEvent.RaiseEvent(-1);
        else if (ParkourScanner.WallRunRightDetected)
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
        Vector3 wallNormal = ParkourScanner.WallRunRightDetected ? ParkourScanner.RightWallrunHit.normal : ParkourScanner.LeftWallrunHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, transform.TransformDirection(Vector3.up));
        Vector3 finalMove = wallForward * wallRunSpeed;

        if(ParkourScanner.WallRunLeftDetected)
            characterController.Move((finalMove + yMove + (-transform.right * 5)) * Time.deltaTime);
        else if(ParkourScanner.WallRunRightDetected)
            characterController.Move((-finalMove + yMove + (transform.right * 5)) * Time.deltaTime);


    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
        if(playerState == EPlayerState.Moving || playerState == EPlayerState.Idle)
        {
            wallRunComboCurrent = 1;
            CanWallRunRight = true;
            CanWallRunLeft = true;
            canWallRun = true;
        }
    }
}
