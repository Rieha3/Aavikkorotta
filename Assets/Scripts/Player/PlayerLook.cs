using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private Transform playerModel;
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private float mouseSensitivity = 1.0f;
    [SerializeField] private float gamepadSensitivity = 180.0f;
    [SerializeField] private float pitchLimit = 85.0f;
    [SerializeField] private bool lockCursor = true;


    private bool lookAt = false;
    [SerializeField] private Quaternion lookAtTarget;
    private float lerpTime = 1f;
    private float currentLerpTime;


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

        if (lookAt)
        {
            currentLerpTime += Time.deltaTime;
            if (currentLerpTime > lerpTime)
            {
                currentLerpTime = lerpTime;
                lookAt = false;
                playerModel.transform.localRotation = Quaternion.identity;
            }
            float perc = currentLerpTime / lerpTime;
            playerCamera.transform.localRotation = Quaternion.Lerp(playerCamera.transform.localRotation, lookAtTarget, perc);
            playerModel.transform.localRotation = lookAtTarget;
            return;
        }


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

    public void SetLookDirection(Vector3 wallForward)
    {
        //playerCamera.transform.localRotation = Quaternion.FromToRotation(transform.forward, wallForward);
        lookAtTarget = Quaternion.FromToRotation(transform.forward, wallForward);
        currentLerpTime = 0;
        lookAt = true;
    }
}
