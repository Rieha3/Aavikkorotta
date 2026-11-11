using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour, IPlayerInput
{
    private InputAction lookInput;

    [SerializeField] private Transform playerRig;
    [SerializeField] private Transform freeLookRotatepoint;
    [SerializeField] private CinemachineCamera activeCamera;
    [SerializeField] private CinemachineCamera normalCamera;
    [SerializeField] private CinemachineCamera rollCamera;

    [SerializeField] private bool isGamepad = false;
    [SerializeField] private float mouseSensitivity = 1.0f;
    [SerializeField] private float gamepadSensitivity = 180.0f;
    [SerializeField] private float pitchLimit = 85.0f;
    [SerializeField] private float yawLimit = 135f;

    [SerializeField] private bool lockCursor = true;

    [SerializeField] private bool lockCamera = false;
    [SerializeField] private bool blockLookRight = false;
    [SerializeField] private bool blockLookLeft = false;
    private bool lookAt = false;
    [SerializeField] private bool freeLook  = false;
    [SerializeField] private Quaternion lookAtTarget;
    private float lerpTime = 1f;
    private float currentLerpTime;

    private float pitch = 0.0f;
    private float yaw = 0.0f;
    [SerializeField] private float cameraLocalYaw = 0.0f;
    private Vector2 lookDir = Vector2.zero;

    [Header("Broadcasting Events")]
    [SerializeField] private FloatEventChannelSO freeLookCameraAngleChangedEvent;
    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private BoolEventChannelSO lockCameraEvent;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += CheckfreeLook;
        lockCameraEvent.OnEventRaised += LockCamera;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= CheckfreeLook;
        lockCameraEvent.OnEventRaised -= LockCamera;
    }
    private void Start()
    {
        if(activeCamera == null)
        {
            activeCamera = normalCamera;
        }
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        CheckControlScheme();
    }

    private void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }



    private void Update()
    {
        Vector2 look = lookInput.ReadValue<Vector2>();


        if (isGamepad)
        {
            look *= gamepadSensitivity * Time.deltaTime; // sitck = rate
        }
        else
        {
            look *= mouseSensitivity;              // mouse = delta
        }
        //Yaw on the body , pitch on the camera

        if (lockCamera)
            return;


        cameraLocalYaw = transform.localRotation.eulerAngles.y;
        pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
        normalCamera.transform.localRotation = Quaternion.Euler(pitch, 0.0f, 0.0f);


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
            float angleDiffrence = Quaternion.Angle(transform.rotation, transform.root.rotation);

            Debug.Log("Freelook Angle: " + angleDiffrence + " angleLimit: " + yawLimit + " Rotate point: " + freeLookRotatepoint.localRotation.eulerAngles.y);

            //PLAYER CAN MOVING QUICKLY BREAK THE LIMITS! FIIIIIIIIIIIIIIXXXX!!!!!

            if(look.x < 0)
            {
                if (angleDiffrence < yawLimit && !blockLookLeft)
                {
                    transform.Rotate(Vector3.up * look.x);
                    freeLookRotatepoint.Rotate(Vector3.up * look.x);
                }
                else if(angleDiffrence >= yawLimit)
                {
                    blockLookLeft = true;
                }
                else
                {
                    blockLookLeft = false;
                }
            }
            else if(look.x > 0)
            {
                if (angleDiffrence < yawLimit && !blockLookRight)
                {
                    transform.Rotate(Vector3.up * look.x);
                    freeLookRotatepoint.Rotate(Vector3.up * look.x);
                }
                else if (angleDiffrence >= yawLimit)
                {
                    blockLookRight = true;
                }
                else
                {
                    blockLookRight = false;
                }
            }

            freeLookCameraAngleChangedEvent.RaiseEvent(freeLookRotatepoint.rotation.eulerAngles.y);
        }
        //if (freeLook)
        //{
        //    float eulerAngle = transform.rotation.eulerAngles.y + transform.root.localRotation.eulerAngles.y;
        //    float angleLimit = yawLimit + transform.root.localRotation.eulerAngles.y;

        //    // PLAYER CAN MOVING QUICKLY BREAK THE LIMITS!
        //    if (transform.rotation.eulerAngles.y <= angleLimit && look.x > 0 || angleLimit >= 180 && look.x > 0)
        //    {
        //        transform.Rotate(Vector3.up * look.x);
        //        freeLookRotatepoint.Rotate(Vector3.up * look.x);
        //    }
        //    else if (transform.rotation.eulerAngles.y >= 360 - angleLimit && look.x < 0 || angleLimit <= 180 && look.x < 0)
        //    {
        //        transform.Rotate(Vector3.up * look.x);
        //        freeLookRotatepoint.Rotate(Vector3.up * look.x);
        //    }
        //    freeLookCameraAngleChangedEvent.RaiseEvent(freeLookRotatepoint.rotation.eulerAngles.y);
        //}
        else
        {
            transform.root.Rotate(Vector3.up * look.x);
            //playerRig.Rotate(Vector3.up * look.x);
        }

    }
    public void Init(InputActionMap moveInputMap)
    {
        this.lookInput = moveInputMap.FindAction("look");
    }
    public void SetLookDirection(Vector2 lookDir)
    {
        this.lookDir = lookDir;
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
    private void LockCamera(bool locked)
    {
        if(locked)
        {
            lockCamera = true;
            activeCamera = rollCamera;
            normalCamera.Priority = -10;
            rollCamera.Priority = 10;
            ResetCameraRotation();

        }
        else
        {
            lockCamera = false;
            activeCamera = normalCamera;
            normalCamera.Priority = 10;
            rollCamera.Priority = -10;
        }
    }
    public void OnControlsChanged(PlayerInput input)
    {
        CheckControlScheme();
    }

    private void CheckControlScheme()
    {
        if (lookInput == null)
            return;

        //if (lookInput.activeControl != null && lookInput.activeControl.device is Gamepad)
        //{
        //    isGamepad = true;
        //}
        //else
        //{
        //    isGamepad = false;
        //}
        //Debug.Log("Active control scheme: " + lookInput.activeControl.name);
    }
}
