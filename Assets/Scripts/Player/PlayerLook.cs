using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private float mouseSensitivity = 1.0f;
    [SerializeField] private float gamepadSensitivity = 180.0f;
    [SerializeField] private float pitchLimit = 85.0f;
    [SerializeField] private bool lockCursor = true;

    private InputAction lookInput;
    private float pitch = 0.0f;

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
        transform.Rotate(Vector3.up * look.x);

        pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0.0f, 0.0f);
    }
}
