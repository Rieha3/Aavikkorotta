using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class CameraSettings : MonoBehaviour
{
    private Camera _camera;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform headTransform;
    [SerializeField] private float origYpos;
    [SerializeField] private float offsetYpos;
    [SerializeField] private float offsetZpos;

    [SerializeField] private float crouchYpos;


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

    private void Awake()
    {
        _camera = Camera.main;
        offsetYpos = origYpos;
    }

    private void FixedUpdate()
    {
        if (_camera != null && headTransform != null)
        {
            _camera.gameObject.transform.position = new Vector3(headTransform.position.x, playerTransform.position.y + offsetYpos, headTransform.position.z);
        }
    }

    private void OnChangePlayerState(EPlayerState state)
    {
        if(state == EPlayerState.Sliding || state == EPlayerState.Crouching)
        {
            offsetYpos = crouchYpos;
        }
        else
        {
            offsetYpos = origYpos;
        }
    }

    private void TiltCamera(float angle)
    {
        _camera.transform.Rotate(Vector3.right, 45);
    }
}