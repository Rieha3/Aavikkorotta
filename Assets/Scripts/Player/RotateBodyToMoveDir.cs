using Unity.VisualScripting;
using UnityEngine;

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
    [SerializeField] private TransformEventChannelSO onLockPlayerModelRotationEvent;


    // FIX REFERENCE!
    PlayerState playerState;
   

    private Quaternion startRot;
    public float lerpSpeed = 2.5f;

    [SerializeField] private bool rotationLocked = false;
    [SerializeField] private Transform lockTargetTransform = null;


private void OnEnable()
    {
        onLockPlayerModelRotationEvent.OnEventRaised += LockPlayerRotationToTarget;
    }
    private void OnDisable()
    {
        onLockPlayerModelRotationEvent.OnEventRaised -= LockPlayerRotationToTarget;
    }

    private void Awake()
    {
        playerState = GetComponent<PlayerState>();
        startRot = transform.rotation;
    }
    private void LockPlayerRotationToTarget(Transform targetTransform)
    {
        rotationLocked = true;
        lockTargetTransform = transform;


        Quaternion lookOnLook = Quaternion.LookRotation(lockTargetTransform.position - playerRig.transform.position);
        // PLAYER MODEL IS ROTATED FUNNILLY IN x Axis (-90)!!
        //lookOnLook.x = playerRig.transform.rotation.x;



        playerRig.transform.rotation = targetTransform.rotation;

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

        if (playerState.CurrentPlayerState == EPlayerState.Climbing && lockTargetTransform != null)
        {
            return;
        }

        else if(playerState.CurrentPlayerState != EPlayerState.Idle || playerState.CurrentPlayerState != EPlayerState.Moving || playerState.CurrentPlayerState != EPlayerState.Jumping)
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

        Quaternion lookOnLook = Quaternion.LookRotation(targetTransform.position - playerRig.transform.position);
        //Quaternion lookOnLook2 = Quaternion.LookRotation(targetTransform.position - playerHeadRotationPoint.transform.position);

        playerRig.transform.rotation = Quaternion.Slerp(playerRig.transform.rotation, lookOnLook, Time.deltaTime * lerpSpeed);
        //playerHeadRotationPoint.transform.rotation = Quaternion.Slerp(playerHeadRotationPoint.transform.rotation, lookOnLook2, Time.deltaTime * lerpSpeed);
    }
    private void LerpRotation(Transform targetTransform, bool lockY)
    {
        if (targetTransform == null)
            return;


        Quaternion lookOnLook = Quaternion.LookRotation(targetTransform.position - playerRig.transform.position);
        lookOnLook.y = playerRig.transform.rotation.y;
        //Quaternion lookOnLook2 = Quaternion.LookRotation(targetTransform.position - playerHeadRotationPoint.transform.position);

        playerRig.transform.rotation = Quaternion.Slerp(playerRig.transform.rotation, lookOnLook, Time.deltaTime * lerpSpeed);
        //playerHeadRotationPoint.transform.rotation = Quaternion.Slerp(playerHeadRotationPoint.transform.rotation, lookOnLook2, Time.deltaTime * lerpSpeed);
    }


}