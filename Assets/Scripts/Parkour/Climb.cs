using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
public class Climb : MonoBehaviour
{
    private CharacterController characterController;

    [Header("Climbing")]
    [SerializeField] private float scanDistanceInClimb;
    [SerializeField] private float scanDistanceInJump;
    [SerializeField] private float scanRadius;
    [SerializeField] private LayerMask climbLayers;
    [SerializeField] private float climbSpeed = 2f;
    [SerializeField] private float climbLerpSpeed = 2f;

    [SerializeField] private EPlayerState playerState;

    private InputAction moveInput;
    private InputAction jumpInput;
    private InputAction crouchInput;

    [SerializeField] private Vector3 directionVector = Vector3.zero;
    [SerializeField] private Vector2 climbDirection = Vector2.zero;
    [SerializeField] private bool isTransitioning = false;

    [SerializeField] private Transform climbPointTransform = null;
    [SerializeField] private Transform targetClimbTransform = null;
    [SerializeField] private Transform currentClimbTransform = null;
    private RaycastHit wallHit;

    private Lerp lerp = new();

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private Vector3EventChannelSO lockPlayerModelRotationEvent;
    [SerializeField] private TransformEventChannelSO onClimbPointUpdatedEvent;


    [Header("Listen Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private void OnEnable()
    {
        moveInput = InputSystem.actions["move"];
        jumpInput = InputSystem.actions["jump"];
        crouchInput = InputSystem.actions["crouch"];

        jumpInput.performed += Jumped;
        moveInput.started += Moved;
        crouchInput.performed += Crouched;

        onPlayerStateChangedEvent.OnEventRaised += OnChangePlayerState;
    }
    private void OnDisable()
    {
        moveInput.started -= Moved;
        jumpInput.performed -= Jumped;
        crouchInput.performed -= Crouched;

        onPlayerStateChangedEvent.OnEventRaised -= OnChangePlayerState;
    }
    private void Start()
    {
        characterController = GetComponent<CharacterController>();
    }

    private void FixedUpdate()
    {
        if (characterController == null)
            return;


        // Race conditon with "Moved" method. climbDirection will be 0!
        climbDirection = moveInput.ReadValue<Vector2>();


        if(playerState == EPlayerState.Jumping && Physics.SphereCast(climbPointTransform.position, scanRadius, Vector3.up, out RaycastHit hit, scanDistanceInJump, climbLayers))
        {
            wallHit = hit;
            changePlayerStateEvent.RaiseEvent(EPlayerState.Climbing);
            targetClimbTransform = hit.transform;
            lockPlayerModelRotationEvent.RaiseEvent(wallHit.normal);
            onClimbPointUpdatedEvent.RaiseEvent(wallHit.transform);
            changePlayerSpeedEvent.RaiseEvent(0);
            directionVector = (targetClimbTransform.position - climbPointTransform.position).normalized;
            isTransitioning = true;
        }

        if (playerState != EPlayerState.Climbing || targetClimbTransform == null || !isTransitioning)
        {
            lerp.ResetLerp();
            return;
        }
        if (directionVector != Vector3.zero)
        {
            float speed = lerp.LerpFloatSmooth(0, climbSpeed, climbLerpSpeed);

            characterController.Move(directionVector * speed * Time.deltaTime);
            directionVector = (targetClimbTransform.position - climbPointTransform.position).normalized;
            Debug.Log("Climbing to: " + targetClimbTransform.name + "Distance: " + Vector3.Distance(targetClimbTransform.position, climbPointTransform.position));
        }
        if (Vector3.Distance(targetClimbTransform.position, climbPointTransform.position) < 0.2f)
        {
            directionVector = Vector3.zero;
            currentClimbTransform = targetClimbTransform;

            if(currentClimbTransform.TryGetComponent<ParkourObject>(out var parkourObject))
            {
                if(Tools.IsInLayerMask(LayerMask.NameToLayer("LedgeClimb"), parkourObject.parkourMask))
                {
                    changePlayerStateEvent.RaiseEvent(EPlayerState.Hanging);
                }
            }

            targetClimbTransform = null;
            isTransitioning = false;
            lerp.ResetLerp();
        }

        if(climbDirection != Vector2.zero && !isTransitioning)
        {
            climbDirection = moveInput.ReadValue<Vector2>();
            FindNextClimbPoint(climbDirection);
            UpdateClimb();
        }
    }

    private void Moved(InputAction.CallbackContext ctx)
    {
        if (playerState == EPlayerState.Climbing && !isTransitioning)
        {
            // ???
            climbDirection = moveInput.ReadValue<Vector2>();
            FindNextClimbPoint(climbDirection);
            UpdateClimb();
        }
    }
    private void Jumped(InputAction.CallbackContext ctx)
    {

        // ADD MORE JUMP MECHANICS DURING CLIMB HERE

        if(characterController.isGrounded)
        {
            FindNextClimbPoint(new Vector2(0, 1));
            if(targetClimbTransform != null)
            {
                Debug.Log("Start Climb");
                //ConstraintRotation();
                directionVector = (targetClimbTransform.position - climbPointTransform.position).normalized;
                changePlayerStateEvent.RaiseEvent(EPlayerState.Climbing);

                // THIS
                Vector3 normal = Vector3.ProjectOnPlane(wallHit.normal, Vector3.up);
                normal.Normalize();

                //???
                Vector3 wallTowards = Vector3.Cross(normal, Vector3.up);

                // FIX REFERENCE! DEPENDENCY INJECTION?

                PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
                if (playerLook != null)
                {
                    //playerLook.SetLookDirection(-wallTowards);

                }

                isTransitioning = true;

                lockPlayerModelRotationEvent.RaiseEvent(normal);
                onClimbPointUpdatedEvent.RaiseEvent(wallHit.transform);
                changePlayerSpeedEvent.RaiseEvent(0);
            }
        }

        // "Hanging" state may cause problems here

        //else if(playerState == EPlayerState.Climbing)
        //{
        //    currentClimbTransform = FindNextClimbPoint(moveInput.ReadValue<Vector2>());
        //    if (currentClimbTransform != null)
        //    {
        //        Debug.Log("Continue Climb");
        //        directionVector = (currentClimbTransform.position - transform.position).normalized;
        //        isTransitioning = true;

        //        changePlayerSpeedEvent.RaiseEvent(0);
        //    }
        //}
    }
    private void Crouched(InputAction.CallbackContext ctx)
    {
        if(playerState == EPlayerState.Climbing && !isTransitioning)
        {
            isTransitioning = false;
            targetClimbTransform = null;
            directionVector = Vector3.zero;

            // Make a check to see which state to change to. Falling maybe?

            PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
            //playerLook.ResetLookDirection();
            //transform.localRotation = Quaternion.identity;


            changePlayerStateEvent.RaiseEvent(EPlayerState.Falling);

            //changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
        }
    }
    private void FindNextClimbPoint(Vector2 direction)
    {
        if (direction == Vector2.zero)
            return;
        if (isTransitioning)
            return;

        // Beware of Transforms inside walls!!

        Transform farthestClimbTransform = null;
        float longestClimbDistance = 0;
        // DrawRay shows only the direction, not the radius of the spherecast
        Debug.DrawRay(climbPointTransform.position, direction * scanDistanceInClimb, Color.darkRed);
        RaycastHit[] climbPoints = Physics.SphereCastAll(climbPointTransform.position, scanRadius, direction, scanDistanceInClimb, climbLayers);
        for (int i = 0; i < climbPoints.Length; i++)
        {
            if (climbPoints[i].transform.TryGetComponent<ParkourObject>(out var obj))
            {
                if (!Tools.IsInLayerMask(LayerMask.NameToLayer("Climbing"), obj.parkourMask))
                    continue;
            }

            if (climbPoints[i].transform == currentClimbTransform && currentClimbTransform != null)
                continue;

            float distance = Vector3.Distance(climbPointTransform.position, climbPoints[i].transform.position);
            if (distance > longestClimbDistance)
            {
                farthestClimbTransform = climbPoints[i].transform;
                wallHit = climbPoints[i];
                longestClimbDistance = distance;
            }
        }
        if(farthestClimbTransform != null)
            Debug.Log("Next Climb spot: " + farthestClimbTransform + "Distance: " + Vector3.Distance(climbPointTransform.position, farthestClimbTransform.position));

        if(targetClimbTransform != currentClimbTransform)
            targetClimbTransform = farthestClimbTransform;
    }
    private void UpdateClimb()
    {
        if (targetClimbTransform != null)
        {
            Debug.Log("Continue Climb");
            directionVector = (targetClimbTransform.position - climbPointTransform.position).normalized;

            Vector3 normal = Vector3.ProjectOnPlane(wallHit.normal, Vector3.up);
            normal.Normalize();

            lockPlayerModelRotationEvent.RaiseEvent(normal);
            onClimbPointUpdatedEvent.RaiseEvent(wallHit.transform);
            changePlayerSpeedEvent.RaiseEvent(0);

            isTransitioning = true;
        }
    }
    private void StopClimb()
    {
        isTransitioning = false;
        currentClimbTransform = null;
        targetClimbTransform = null;
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;

        if(playerState != EPlayerState.Climbing || playerState != EPlayerState.Hanging)
        {
            StopClimb();
        }
    }
}
