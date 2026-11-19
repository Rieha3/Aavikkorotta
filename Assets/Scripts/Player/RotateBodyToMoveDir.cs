using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder;

public class RotateBodyToMoveDir : MonoBehaviour
{
    [SerializeField] private Transform playerRig;

    //[SerializeField] private Transform playerHeadRotationPoint;

    [SerializeField] private Transform lookPointLeft;
    [SerializeField] private Transform lookPointLeftFrwd;
    [SerializeField] private Transform lookPointRight;
    [SerializeField] private Transform lookPointRightFrwd;
    [SerializeField] private Transform lookPointForward;


    [Header("Listening to Events")]
    [SerializeField] private Vector3EventChannelSO onLockPlayerModelRotationEvent;
    [SerializeField] private TransformEventChannelSO onClimbPointUpdatedEvent;
    [SerializeField] private Vector3EventChannelSO onClimbPointUpdatedWallNormalEvent;
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;


    // FIX REFERENCE!
    PlayerState playerState;
    InputAction moveInput;
   
    private Quaternion startRot;
    public float lerpSpeed = 2.5f;

    [SerializeField] private bool rotationLocked = false;
    [SerializeField] private Transform lockTargetTransform = null;
    private Vector3 hitNormal;

    private IEnumerator turnRootToTarget = null;
    private IEnumerator turnRootToTargetNormal = null;


    private void OnEnable()
    {
        onLockPlayerModelRotationEvent.OnEventRaised += LockPlayerBodyRotationToTarget;
        onClimbPointUpdatedEvent.OnEventRaised += FaceRootGameObjectToTarget;
        onClimbPointUpdatedWallNormalEvent.OnEventRaised += FaceRootGameObjectToTarget;
        onPlayerStateChangedEvent.OnEventRaised += UpdateRotations;
    }
    private void OnDisable()
    {
        onLockPlayerModelRotationEvent.OnEventRaised -= LockPlayerBodyRotationToTarget;
        onClimbPointUpdatedEvent.OnEventRaised -= FaceRootGameObjectToTarget;
        onClimbPointUpdatedWallNormalEvent.OnEventRaised -= FaceRootGameObjectToTarget;
        onPlayerStateChangedEvent.OnEventRaised -= UpdateRotations;
    }

    private void Awake()
    {
        playerState = transform.root.GetComponent<PlayerState>();
        startRot = transform.rotation;
        moveInput = InputSystem.actions["move"];
    }
    private void LockPlayerBodyRotationToTarget(Vector3 normal)
    {
        //lockTargetTransform = targetTransform;
        hitNormal = normal;
        rotationLocked = true;
        //Quaternion lookOnLook = Quaternion.LookRotation(lockTargetTransform.position - playerRig.transform.position);
        // PLAYER MODEL IS ROTATED FUNNILLY IN x Axis (-90)!!
        //lookOnLook.x = playerRig.transform.rotation.x;
        //playerRig.transform.rotation = targetTransform.rotation;
    }

    private void Update()
    {
        Vector2 moveVector = moveInput.ReadValue<Vector2>();
        RotateBody(moveVector);
    }

    public void RotateBody(Vector2 moveInput)
    {
        //if (moveInput.x < 0 && moveInput.y > 0)
        //{
        //    playerRig.LookAt(lookPointLeftFrwd);
        //}
        //else if(moveInput.x < 0)
        //{
        //    playerRig.LookAt(lookPointLeft);
        //}
        //else if (moveInput.x > 0 && moveInput.y > 0)
        //{
        //    playerRig.LookAt(lookPointRightFrwd);
        //}
        //else if (moveInput.x > 0)
        //{
        //    playerRig.LookAt(lookPointRight);
        //}
        //else if (moveInput == Vector2.zero)
        //{
        //    playerRig.LookAt(lookPointForward);

        if (playerState.CurrentPlayerState == EPlayerState.Hanging)
        {
            LerpRotation(lookPointForward);
            Debug.Log("Rotate body to wall");
            return;
        }

        if (playerState.CurrentPlayerState == EPlayerState.Climbing)
        {
            LerpRotation(lookPointForward);
            Debug.Log("Rotate body to wall");
            return;
        }

        else if(playerState.CurrentPlayerState != EPlayerState.Idle && playerState.CurrentPlayerState != EPlayerState.Moving && playerState.CurrentPlayerState != EPlayerState.Jumping && playerState.CurrentPlayerState != EPlayerState.Crouching)
        {
            LerpRotation(lookPointForward);
        }
        else if (moveInput.x < 0 && moveInput.y > 0 && lookPointLeftFrwd != null)
        {
            LerpRotation(lookPointLeftFrwd);
        }
        else if (moveInput.x < 0 && lookPointLeft != null)
        {
            LerpRotation(lookPointLeft);
        }
        else if (moveInput.x > 0 && moveInput.y > 0 && lookPointRightFrwd != null)
        {
            LerpRotation(lookPointRightFrwd);
        }
        else if (moveInput.x > 0 && lookPointRight != null)
        {
            LerpRotation(lookPointRight);
        }
        else if (moveInput == Vector2.zero || moveInput.y != 0)
        {
            LerpRotation(lookPointForward);
        }
        else
        {
            LerpRotation(lookPointForward);
        }
    }

    private void LerpRotation(Transform targetTransform)
    {
        if (targetTransform == null)
            return;

        Vector3 lookPoint = targetTransform.position;
        Quaternion lookOnLook = Quaternion.LookRotation(lookPoint - playerRig.transform.position, Vector3.up);

        if (playerRig.transform.rotation == lookOnLook)
            return;


        //Quaternion lookOnLook2 = Quaternion.LookRotation(targetTransform.position - playerHeadRotationPoint.transform.position);

        playerRig.transform.rotation = Quaternion.Slerp(playerRig.transform.rotation, lookOnLook, Time.deltaTime * lerpSpeed);
        //playerHeadRotationPoint.transform.rotation = Quaternion.Slerp(playerHeadRotationPoint.transform.rotation, lookOnLook2, Time.deltaTime * lerpSpeed);
    }
    private void LerpRotation(Transform targetTransform, bool lockY)
    {
        if (targetTransform == null)
            return;

        Vector3 lookPoint = targetTransform.position;
        //Quaternion lookOnLook = Quaternion.LookRotation(lookPoint - playerRig.transform.position, Vector3.forward);
        //Quaternion lookOnLook2 = Quaternion.LookRotation(targetTransform.position - playerHeadRotationPoint.transform.position);

        //playerRig.transform.Rotate(0, Mathf.Lerp(playerRig.transform.rotation.y, targetTransform.rotation.y, Time.deltaTime * lerpSpeed), 0);

        //playerRig.transform.rotation = Quaternion.Slerp(playerRig.transform.rotation, targetTransform.rotation, Time.deltaTime * lerpSpeed);

        // CHANGE X TO 0 WHEN MODEL UPDATES. Not
        //playerRig.transform.rotation = Quaternion.LookRotation(-hit.normal, transform.up);

        //playerRig.transform.LookAt(new Vector3(-90, targetTransform.position.y, targetTransform.position.z));

        //playerHeadRotationPoint.transform.rotation = Quaternion.Slerp(playerHeadRotationPoint.transform.rotation, lookOnLook2, Time.deltaTime * lerpSpeed);
    }
    private void LerpRotationTowards(Vector3 normal)
    {
        //playerRig.transform.rotation = Quaternion.LookRotation(-hitNormal, transform.up);
        playerRig.transform.rotation = Quaternion.FromToRotation(Vector3.forward, hitNormal);

        //playerRig.transform.rotation = Quaternion.LookRotation(transform.forward, -hitNormal);

        //transform.root.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);
        //playerRig.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);
    }
    




    private IEnumerator RotatePlayerModelCoRoutine(Transform targetTransform)
    {
        Quaternion targetRotation = Quaternion.identity;

        //if (targetTransform.rotation.eulerAngles.y < 0)
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, 180 - targetTransform.rotation.eulerAngles.y, transform.root.rotation.eulerAngles.z);
        //else
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, 180 - targetTransform.rotation.eulerAngles.y, transform.root.rotation.eulerAngles.z);


        if(playerState.CurrentPlayerState == EPlayerState.Hanging)
        {
            if (targetTransform.rotation.eulerAngles.y < 0)
                targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -1 * targetTransform.rotation.eulerAngles.y - 180, transform.root.rotation.eulerAngles.z);
            else
                targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, targetTransform.rotation.eulerAngles.y - 180, transform.root.rotation.eulerAngles.z);
        }
        else if (playerState.CurrentPlayerState == EPlayerState.Climbing)
        {
            if (targetTransform.rotation.eulerAngles.y < 0)
                targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -1 * targetTransform.rotation.eulerAngles.y + 180, transform.root.rotation.eulerAngles.z);
            else
                targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, targetTransform.rotation.eulerAngles.y - 180, transform.root.rotation.eulerAngles.z);
        }
        else
        {
            if (targetTransform.rotation.eulerAngles.y < 0)
                targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -1 * targetTransform.rotation.eulerAngles.y - 90, transform.root.rotation.eulerAngles.z);
            else
                targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, targetTransform.rotation.eulerAngles.y - 90, transform.root.rotation.eulerAngles.z);
        }


        //if(targetTransform.rotation.eulerAngles.y < 0)
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -targetTransform.rotation.eulerAngles.y + 180, transform.root.rotation.eulerAngles.z);
        //else
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -targetTransform.rotation.eulerAngles.y - 180, transform.root.rotation.eulerAngles.z);


        Debug.Log("Rotate Player to: " + targetTransform.name + ". Target Y Rotation = " + targetTransform.rotation.eulerAngles.y + " Target Y LocalRotation = " + targetTransform.localRotation.eulerAngles.y);

        while (transform.root.rotation != targetRotation)
        {
            transform.root.rotation = Quaternion.Slerp(transform.root.rotation, targetRotation, Time.deltaTime * lerpSpeed);
            yield return null;
        }
    }
    private IEnumerator RotatePlayerModelCoRoutine(Vector3 wallNormal)
    {
        Quaternion targetRotation = Quaternion.identity;

        //if (targetTransform.rotation.eulerAngles.y < 0)
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, 180 - targetTransform.rotation.eulerAngles.y, transform.root.rotation.eulerAngles.z);
        //else
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, 180 - targetTransform.rotation.eulerAngles.y, transform.root.rotation.eulerAngles.z);

        Quaternion rot = Quaternion.LookRotation(-wallNormal, Vector3.up);


        if (playerState.CurrentPlayerState == EPlayerState.Hanging)
        {
            targetRotation = rot;
        }
        else if (playerState.CurrentPlayerState == EPlayerState.Climbing)
        {
            targetRotation = rot;
        }
        else
        {
            targetRotation = rot;
        }


        //if(targetTransform.rotation.eulerAngles.y < 0)
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -targetTransform.rotation.eulerAngles.y + 180, transform.root.rotation.eulerAngles.z);
        //else
        //    targetRotation = Quaternion.Euler(transform.root.rotation.eulerAngles.x, -targetTransform.rotation.eulerAngles.y - 180, transform.root.rotation.eulerAngles.z);


        //Debug.Log("Rotate Player to: " + targetTransform.name + ". Target Y Rotation = " + targetTransform.rotation.eulerAngles.y + " Target Y LocalRotation = " + targetTransform.localRotation.eulerAngles.y);

        while (transform.root.rotation != targetRotation)
        {
            transform.root.rotation = Quaternion.Slerp(transform.root.rotation, targetRotation, Time.deltaTime * lerpSpeed);
            yield return null;
        }
    }
    private void FaceRootGameObjectToTarget(Transform targetTransform)
    {
        if(turnRootToTarget != null)
        {
            StopCoroutine(turnRootToTarget);
            turnRootToTarget = null;
        }

        turnRootToTarget = RotatePlayerModelCoRoutine(targetTransform);
        StartCoroutine(turnRootToTarget);
    }
    private void FaceRootGameObjectToTarget(Vector3 wallNormal)
    {
        if (turnRootToTargetNormal != null)
        {
            StopCoroutine(turnRootToTargetNormal);
            turnRootToTargetNormal = null;
        }

        turnRootToTargetNormal = RotatePlayerModelCoRoutine(wallNormal);
        StartCoroutine(turnRootToTargetNormal);
    }



    private void UpdateRotations(EPlayerState state)
    {
        if (turnRootToTarget != null)
        {
            StopCoroutine(turnRootToTarget);
            turnRootToTarget = null;
        }
        if(turnRootToTargetNormal != null)
        {
            StopCoroutine(turnRootToTargetNormal);
            turnRootToTargetNormal= null;
        }
    }
}