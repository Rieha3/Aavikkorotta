using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;


public class LedgeClimb : MonoBehaviour
{
    //private enum EPlayerState { Moving, Hanging, Climbing }
  
  
   [Header("Wiring")]
   //[SerializeField] private PlayerController playerController;
    [SerializeField] private LedgeDetector ledgeDetector;
    [SerializeField] private Transform playerRig;


    [Header("Hang")]
    [SerializeField] private float hangDownOffset = 1.6f; 
    [SerializeField] private float hangBackOffset = 0.33f;

    [Header("Climb")]
    [SerializeField] private float climbUpDuration = 0.45f;
    [SerializeField] private float climbStandUp = 1.0f;
    [SerializeField] private float climbForwardInset = 0.6f;


    [SerializeField] private bool requireFalling = true;
    [SerializeField] private float regrabDelay = 0.35f;
    [SerializeField] private float dropPushBack = 0.15f;

    


    private CharacterController cc;
    private InputAction jumpInput;
    private InputAction moveInput;
    [SerializeField] private EPlayerState state = EPlayerState.Moving;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private TransformEventChannelSO onClimbPointUpdatedEvent;

    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onChangePlayerStateEvent;


    private float releaseAt = -99f;
    private float prevY;

    private void OnEnable()
    {
        onChangePlayerStateEvent.OnEventRaised += ChangePlayerState;
    }
    private void OnDisable()
    {
        onChangePlayerStateEvent.OnEventRaised -= ChangePlayerState;
    }


    private void Start()
    {
        state = EPlayerState.Moving;
        cc = transform.root.GetComponent<CharacterController>();
        jumpInput = InputSystem.actions["Jump"];
        moveInput = InputSystem.actions["Move"];
        prevY = transform.position.y;
    }


    private void Update()
    {
        switch (state)
        {
            //case EPlayerState.Moving: TryGrab(); break;
            case EPlayerState.Jumping: TryGrab(); break;
            case EPlayerState.Falling: TryGrab(); break;
            case EPlayerState.Hanging: UpdateHang(); break;
            case EPlayerState.Climbing:  break;
            case EPlayerState.Vaulting: break;
        }
        prevY = transform.position.y;
    }

    private void TryGrab()
    {
        if (Time.time - releaseAt < regrabDelay) { Debug.Log("[Ledge] blocked: regrab delay", this); return; }
        if (cc.isGrounded)      return; 
        if (!ledgeDetector.LedgeDetected) return;
        if (requireFalling && transform.position.y >= prevY - 0.0001f)  { Debug.Log("[Ledge] blocked: not falling", this);   return; }

        Debug.Log("Start Hang");
        StartHang();
    }

    private void StartHang()
    {
        //if (playerController!= null) playerController.enabled = false;

        Vector3 hangPos = ledgeDetector.LedgePoint + ledgeDetector.WallNormal * hangBackOffset + Vector3.down * hangDownOffset;
        //Warp(hangPos);


        //transform.rotation = Quaternion.LookRotation(-ledgeDetector.WallNormal, Vector3.up);
        //playerRig.transform.rotation = Quaternion.LookRotation(-ledgeDetector.WallNormal, Vector3.up);

        state = EPlayerState.Hanging;
        changePlayerStateEvent?.RaiseEvent(EPlayerState.Hanging);
        onClimbPointUpdatedEvent.RaiseEvent(ledgeDetector.LedgeTransform);
    }

    private void UpdateHang()
    {
        if (jumpInput.WasPressedThisFrame())
        {
            StartCoroutine(ClimbRoutine()); 
            return;
        }

        if (moveInput.ReadValue<Vector2>().y < -0.5f)
        {
            Release();
        }
    }
    private IEnumerator ClimbRoutine()
    {
        changePlayerStateEvent?.RaiseEvent(EPlayerState.Vaulting);
        state = EPlayerState.Vaulting;

        Vector3 start = transform.position;
        Vector3 end = ledgeDetector.LedgePoint - ledgeDetector.WallNormal * climbForwardInset + Vector3.up * climbStandUp;

        cc.enabled = false;

        float t = 0f;
        while (t < climbUpDuration)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, end, t / climbUpDuration);
            yield return null;
        }
        transform.position = end;
        cc.enabled = true;

        EndMove();
    }

    private void Release()
    {
        //Warp(transform.position - ledgeDetector.WallNormal * dropPushBack);
        releaseAt = Time.time;
        EndMove();
    }

    private void EndMove()
    {
        //if (playerController != null) playerController.enabled = true;
        changePlayerStateEvent?.RaiseEvent(EPlayerState.Moving);
        state = EPlayerState.Moving;
    }

    private void ChangePlayerState(EPlayerState state)
    {
        this.state = state;
    }

   /* private void Warp(Vector3 position)
    {
        cc.enabled = false;
        transform.position = position;
        cc.enabled = true;
    } */

}
