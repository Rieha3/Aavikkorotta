using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform freeLookRotatepoint;
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private float mouseSensitivity = 1.0f;
    [SerializeField] private float gamepadSensitivity = 180.0f;
    [SerializeField] private float pitchLimit = 85.0f;
    [SerializeField] private float yawLimit = 135f;

    [SerializeField] private bool lockCursor = true;

    private bool lookAt = false;
    [SerializeField] private bool freeLook  = false;
    [SerializeField] private Quaternion lookAtTarget;
    private float lerpTime = 1f;
    private float currentLerpTime;

    private InputAction lookInput;
    private float pitch = 0.0f;
    private float yaw = 0.0f;

    [Header("Listening to Events")]
    [SerializeField] private TransformEventChannelSO onLockPlayerModelRotationEvent;
    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += CheckfreeLook;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= CheckfreeLook;
    }

    private void Start()
    {
        if(playerCamera == null)
        {
            playerCamera = GetComponentInChildren<CinemachineCamera>();
        }
            
        lookInput = InputSystem.actions["look"];

        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        Vector2 look = lookInput.ReadValue<Vector2>();

        bool isGamepad = lookInput.activeControl != null && lookInput.activeControl.device is Gamepad;

        if (isGamepad)
        {
            look *= gamepadSensitivity * Time.deltaTime; // sitck = rate
        }
        else
        {
            look *= mouseSensitivity;              // mouse = delta
        }
        //Yaw on the body , pitch on the camera

        pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0.0f, 0.0f);

        if (lookAt)
        {
            currentLerpTime += Time.deltaTime;
            if (currentLerpTime > lerpTime)
            {
                currentLerpTime = lerpTime;
                lookAt = false;
            }
            float perc = currentLerpTime / lerpTime;

            //playerCamera.transform.localRotation = Quaternion.Lerp(playerCamera.transform.localRotation, lookAtTarget, perc);
            //playerModel.transform.localRotation = lookAtTarget;

            transform.root.rotation = Quaternion.Lerp(transform.rotation, lookAtTarget, perc);

            return;
        }
        if(freeLook)
        {
            // PLAYER CAN MOVING QUICKLY BREAK THE LIMITS!
            if(transform.rotation.eulerAngles.y <= yawLimit && look.x > 0 || transform.rotation.eulerAngles.y >= 180 && look.x > 0)
            {
                transform.Rotate(Vector3.up * look.x);
                freeLookRotatepoint.Rotate(Vector3.up * look.x);
            }
            else if(transform.rotation.eulerAngles.y >= 360 - yawLimit && look.x < 0 || transform.rotation.eulerAngles.y <= 180 && look.x < 0)
            {
                transform.Rotate(Vector3.up * look.x);
                freeLookRotatepoint.Rotate(Vector3.up * look.x);
            }
        }
        else
        {
            transform.root.Rotate(Vector3.up * look.x);
            //playerRig.Rotate(Vector3.up * look.x);
        }

    }
    public void SetLookDirection(Vector3 wallForward)
    {
        Quaternion currentRot = Quaternion.LookRotation(transform.forward);
        Quaternion wallRot = Quaternion.LookRotation(wallForward);
        lookAtTarget = Quaternion.RotateTowards(currentRot, wallRot, 360);

        currentLerpTime = 0;
        lookAt = true;
    }
    public void ResetLookDirection()
    {
        lookAt = false;
    }

    public void CheckfreeLook(EPlayerState playerState)
    {
        if(playerState == EPlayerState.Climbing || playerState == EPlayerState.Hanging)
        {
            freeLook = true;
            ResetCameraRotation();
        }
        else
        {
            freeLook = false;
            ResetCameraRotation();
        }
    }
    private void ResetCameraRotation()
    {
        transform.localRotation = Quaternion.identity;
        freeLookRotatepoint.localRotation = Quaternion.identity;
    }
}
