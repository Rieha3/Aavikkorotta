using UnityEngine;
using UnityEngine.EventSystems;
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

    private Vector2 moveVector;

    [SerializeField] private float wallCheckRayLength = 1f;
    [SerializeField] private LayerMask wallRunLayerMask;


    [Header("Wallrunning")]
    [SerializeField] private float wallRunSpeed;
    [SerializeField] private float wallRunHeightBoostRate;
    [SerializeField] private float wallRunHeightDegradeRate;
    [SerializeField] private float wallRunTimer;
    [SerializeField] private float wallRunMaxTime;


    [SerializeField] private bool wallRunRight = false;
    [SerializeField] private bool wallRunLeft = false;

    private RaycastHit rightHit;
    private RaycastHit leftHit;


    [SerializeField] private EPlayerState playerState;

    //[Header("Listen Events")]
    //[SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO tiltCameraEvent;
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
    }

    private void Jumped(InputAction.CallbackContext ctx)
    {
        CheckWallRun(RayDirection.Right);
        CheckWallRun(RayDirection.Left);
        if (wallRunLeft || wallRunRight && playerState != EPlayerState.WallRunning)
        {
            Debug.Log("Wallrun");
            StartWallRun();
        }
        else if(playerState == EPlayerState.WallRunning)
        {
            // Bounce from wall
            StopWallRun();
        }
    }
    private void StartWallRun()
    {
        wallRunTimer = 0;
        changePlayerStateEvent.RaiseEvent(EPlayerState.WallRunning);


        // MAGIC NUMBERS!!
        if(wallRunLeft)
            tiltCameraEvent.RaiseEvent(-45);
        else if (wallRunRight)
            tiltCameraEvent.RaiseEvent(45);
    }
    private void StopWallRun()
    {
        changePlayerStateEvent.RaiseEvent(EPlayerState.Moving);
        wallRunLeft = false;
        wallRunRight = false;
        wallRunTimer = 0;
        tiltCameraEvent.RaiseEvent(0);
    }
    private void Wallrunning()
    {
        float heightBoost = 0;
        wallRunTimer += Time.deltaTime;

        if (wallRunTimer > wallRunMaxTime)
            StopWallRun();

        if(wallRunTimer < wallRunMaxTime / 2)
        {
            heightBoost = wallRunHeightBoostRate - wallRunTimer;
        }
        else if (wallRunTimer > wallRunMaxTime / 2)
        {
            heightBoost = -wallRunHeightDegradeRate - wallRunTimer;
        }

        Vector3 yMove = new Vector3(0, heightBoost, 0);
        Vector3 wallNormal = wallRunRight ? rightHit.normal : leftHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, transform.TransformDirection(Vector3.up));
        Vector3 finalMove = wallForward * wallRunSpeed;

        if(wallRunLeft)
            characterController.Move((finalMove + yMove) * Time.deltaTime);
        else if(wallRunRight)
            characterController.Move((-finalMove + yMove) * Time.deltaTime);

        Debug.Log("Wallrunning");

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
    }
}
