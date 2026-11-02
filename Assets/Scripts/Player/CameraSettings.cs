using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class CameraSettings : MonoBehaviour
{
    private CinemachineCamera _camera;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform freeLookRotatePointTransform;
    [SerializeField] private float origYpos;
    [SerializeField] private float offsetYpos;
    [SerializeField] private float offsetZpos;
    [SerializeField] private float crouchYpos;
    [SerializeField] private float crouchCameraSpeed;

    [SerializeField] private float wallRunDutchSpeed;

    [SerializeField] private float wallRunTargetDutch;
    [SerializeField] private float wallRunCurrentDutch;


    float lerpTime = 1f;
    float currentLerpTime;

    float crouchLerpTime = 1f;
    float currentCrouchLerpTime;


    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO onTiltCameraEvent;



    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
        onPlayerStateChangedEvent.OnEventRaised += CheckFreeLook;
        onTiltCameraEvent.OnEventRaised += TiltCamera;
    }
    private void OnDisable()
    {

        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
        onPlayerStateChangedEvent.OnEventRaised -= CheckFreeLook;
        onTiltCameraEvent.OnEventRaised -= TiltCamera;
    }

    private void Awake()
    {
        _camera = GetComponent<CinemachineCamera>();
        offsetYpos = origYpos;

        freeLookRotatePointTransform.position = headTransform.position;
    }

    private void Update()
    {
        //CrouchCameraPositioning();
        freeLookRotatePointTransform.position = headTransform.position;

        //freeLookRotatePointTransform.position = new Vector3(freeLookRotatePointTransform.position.x, headTransform.position.y, freeLookRotatePointTransform.position.z);

        WallrunCameraDutch();
    }

    private void CrouchCameraPositioning()
    {
        if (_camera != null && headTransform != null)
        {
            if (offsetYpos == crouchYpos)
            {
                crouchLerpTime += Time.deltaTime * crouchCameraSpeed;
                if (crouchLerpTime > lerpTime)
                {
                    crouchLerpTime = lerpTime;
                    //Return?
                }

                float perc = crouchLerpTime / lerpTime;
                _camera.gameObject.transform.position = Vector3.Lerp(_camera.gameObject.transform.position, new Vector3(headTransform.position.x, playerTransform.position.y + offsetYpos, headTransform.position.z), perc);
            }
            else if (offsetYpos == origYpos)
            {
                crouchLerpTime += Time.deltaTime * crouchCameraSpeed;
                if (crouchLerpTime > lerpTime)
                {
                    crouchLerpTime = lerpTime;
                    //Return?
                }

                float perc = crouchLerpTime / lerpTime;
                _camera.gameObject.transform.position = Vector3.Lerp(_camera.gameObject.transform.position, new Vector3(headTransform.position.x, playerTransform.position.y + offsetYpos, headTransform.position.z), perc);
            }
        }
    }

    private void WallrunCameraDutch()
    {
        currentLerpTime += Time.deltaTime * wallRunDutchSpeed;
        if (currentLerpTime > lerpTime)
        {
            currentLerpTime = lerpTime;
            //Return?
        }

        float perc = currentLerpTime / lerpTime;
        //_camera.Lens.Dutch = perc * wallRunTargetDutch;
        _camera.Lens.Dutch = Mathf.Lerp(_camera.Lens.Dutch, wallRunCurrentDutch, perc);
    }

    private void OnChangePlayerState(EPlayerState state)
    {
        if(state == EPlayerState.Sliding || state == EPlayerState.Crouching)
        {
            crouchLerpTime = 0;
            offsetYpos = crouchYpos;
        }
        else
        {
            crouchLerpTime = 0;
            offsetYpos = origYpos;
        }
    }
    private void CheckFreeLook(EPlayerState playerState)
    {
        if (playerState == EPlayerState.Climbing || playerState == EPlayerState.Hanging)
        {
            _camera.Follow = freeLookRotatePointTransform;
        }
        else
        {
            _camera.Follow = headTransform;
        }
    }
    private void TiltCamera(float angle)
    {
        currentLerpTime = 0;
        wallRunCurrentDutch = wallRunTargetDutch * angle;
    }
}