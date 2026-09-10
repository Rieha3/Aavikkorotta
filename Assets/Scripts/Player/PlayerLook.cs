using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float mouseSensitivity = 1.0f;
    [SerializeField] private float gamepadSensitivity = 180.0f;
    [SerializeField] private float pitchLimit = 85.0f;
    [SerializeField] private float cameraTilt = 0f;
    [SerializeField] private bool lockCursor = true;


    //Refactor referene
    private WallRun wallRun;
    private InputAction lookInput;
    private float pitch = 0.0f;


    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO onTiltCameraEvent;

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
        onTiltCameraEvent.OnEventRaised += TiltCamera;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
        onTiltCameraEvent.OnEventRaised -= TiltCamera;
    }
    private void Start()
    {
        if(playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>().transform;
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
        transform.Rotate(Vector3.up * look.x);

        pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
        playerCamera.localRotation = Quaternion.Euler(pitch, 0.0f, 0.0f);
    }
    private void OnChangePlayerState(EPlayerState state)
    {

    }
    private void TiltCamera(float angle)
    {
        //if(angle == 0)
        //    playerCamera.localRotation = Quaternion.Euler(pitch, playerCamera.localRotation.y, 0.0f);

        //else
        //    transform.Rotate(Vector3.forward, angle);
    }
}
