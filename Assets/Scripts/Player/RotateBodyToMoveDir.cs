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


    // FIX REFERENCE!
    PlayerState playerState;
    InputAction moveInput;
   
    private Quaternion startRot;
    public float lerpSpeed = 2.5f;

    [SerializeField] private bool rotationLocked = false;
    [SerializeField] private Transform lockTargetTransform = null;
    private Vector3 hitNormal;


    private void OnEnable()
    {
        onLockPlayerModelRotationEvent.OnEventRaised += LockPlayerBodyRotationToTarget;
    }
    private void OnDisable()
    {
        onLockPlayerModelRotationEvent.OnEventRaised -= LockPlayerBodyRotationToTarget;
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
            return;

        if (playerState.CurrentPlayerState == EPlayerState.Climbing && rotationLocked && hitNormal != null)
        {
            LerpRotationTowards(hitNormal);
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
        //playerRig.transform.rotation = Quaternion.FromToRotation(Vector3.up, hitNormal);

        //playerRig.transform.rotation = Quaternion.LookRotation(Vector3.up, -hitNormal);

        //transform.root.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);
        //playerRig.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);



    }
}