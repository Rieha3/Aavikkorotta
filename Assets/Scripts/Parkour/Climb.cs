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
    private RotationConstraint rotationConstraint;

    [Header("Climbing")]
    [SerializeField] private float scanDistance;
    [SerializeField] private float scanRadius;
    [SerializeField] private LayerMask climbLayers;
    [SerializeField] private float climbSpeed = 2f;

    [SerializeField] private EPlayerState playerState;

    private InputAction moveInput;
    private InputAction jumpInput;
    private InputAction crouchInput;

    private Transform currentClimbTransform = null;
    [SerializeField] private Vector3 directionVector = Vector3.zero;
    [SerializeField] private Vector2 climbDirection = Vector2.zero;
    [SerializeField] private bool isTransitioning = false;
    [SerializeField] private bool lockClimbPointRotation = false;
    private RaycastHit wallHit;


    float lerpTime = 1f;
    float currentLerpTime;

    [Header("Broadcast Events")]
    [SerializeField] private PlayerStateEventChannelSO changePlayerStateEvent;
    [SerializeField] private FloatEventChannelSO changePlayerSpeedEvent;
    [SerializeField] private TransformEventChannelSO lockPlayerModelRotationEvent;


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
        characterController = transform.root.GetComponent<CharacterController>();
        rotationConstraint = GetComponent<RotationConstraint>();
    }
    private void FixedUpdate()
    {
        if (characterController == null)
            return;


        // Race conditon with "Moved" method. climbDirection will be 0!
        climbDirection = moveInput.ReadValue<Vector2>();

        if (playerState != EPlayerState.Climbing || currentClimbTransform == null || !isTransitioning)
        {
            return;
        }

        if(lockClimbPointRotation)
        {
            //transform.localRotation = wallHit.transform.rotation;
        }

        if (directionVector != Vector3.zero)
        {
            characterController.Move(directionVector * climbSpeed * Time.deltaTime);
            directionVector = (currentClimbTransform.position - transform.position).normalized;
            Debug.Log("Climbing to: " + currentClimbTransform.name + "Distance: " + Vector3.Distance(currentClimbTransform.position, transform.position));
        }
        if (Vector3.Distance(currentClimbTransform.position, transform.position) < 0.2f)
        {
            directionVector = Vector3.zero;
            isTransitioning = false;
        }
    }

    private void Moved(InputAction.CallbackContext ctx)
    {
        if (playerState == EPlayerState.Climbing && !isTransitioning)
        {
            // ???
            climbDirection = moveInput.ReadValue<Vector2>();
            currentClimbTransform = FindNextClimbPoint(climbDirection);
            if (currentClimbTransform != null)
            {
                Debug.Log("Continue Climb");
                directionVector = (currentClimbTransform.position - transform.position).normalized;
                isTransitioning = true;


                //lockPlayerModelRotationEvent.RaiseEvent(currentClimbTransform);
                changePlayerSpeedEvent.RaiseEvent(0);
            }
        }
    }
    private void Jumped(InputAction.CallbackContext ctx)
    {
        if(characterController.isGrounded)
        {
            currentClimbTransform = FindNextClimbPoint(new Vector2(0, 1));
            if(currentClimbTransform != null)
            {
                Debug.Log("Start Climb");
                //ConstraintRotation();
                directionVector = (currentClimbTransform.position - transform.position).normalized;

                changePlayerStateEvent.RaiseEvent(EPlayerState.Climbing);

                Vector3 wallNormal = wallHit.normal;
                Vector3 wallTowards = Vector3.Cross(wallNormal, Vector3.up);

                // FIX REFERENCE! DEPENDENCY INJECTION?

                PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
                if (playerLook != null)
                {
                    //playerLook.SetLookDirection(-wallTowards);
                    lockClimbPointRotation = true;

                }

                isTransitioning = true;

                //lockPlayerModelRotationEvent.RaiseEvent(currentClimbTransform);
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
            currentClimbTransform = null;
            directionVector = Vector3.zero;

            // Make a check to see which state to change to. Falling maybe?

            PlayerLook playerLook = FindAnyObjectByType<PlayerLook>();
            //playerLook.ResetLookDirection();

            lockClimbPointRotation = false;
            transform.localRotation = Quaternion.identity;
            ResetConstraintRotation();
            changePlayerStateEvent.RaiseEvent(EPlayerState.Jumping);
        }
    }
    private Transform FindNextClimbPoint(Vector2 direction)
    {
        if (direction == Vector2.zero)
            return null;
        if (isTransitioning)
            return null;

        // Beware of Transforms inside walls!!

        Transform farthestClimbTransform = null;
        float longestClimbDistance = 0;
        // DrawRay shows only the direction, not the radius of the spherecast
        Debug.DrawRay(transform.position, direction * scanDistance, Color.darkRed);
        RaycastHit[] climbPoints = Physics.SphereCastAll(transform.position, scanRadius, direction, scanDistance, climbLayers);

        for (int i = 0; i < climbPoints.Length; i++)
        {
            float distance = Vector3.Distance(transform.position, climbPoints[i].transform.position);
            Debug.Log("Next Climb spot: " + climbPoints[i].transform.name + "Distance: " + distance);

            if (distance > longestClimbDistance)
            {
                farthestClimbTransform = climbPoints[i].transform;
                wallHit = climbPoints[i];
                longestClimbDistance = distance;
            }
        }
        return farthestClimbTransform;
    }
    private void ConstraintRotation()
    {
        ConstraintSource constraintSource = new();
        constraintSource.sourceTransform = currentClimbTransform;
        rotationConstraint.AddSource(constraintSource);
        rotationConstraint.constraintActive = true;
    }
    private void ResetConstraintRotation()
    {
        //if (rotationConstraint.GetSource(0).sourceTransform != null)
        //    rotationConstraint.RemoveSource(0);
    }
    private void OnChangePlayerState(EPlayerState state)
    {
        playerState = state;
    }

    //public IEnumerator ClimbToNextSpot()
    //{
    //    yield return new WaitForFixedUpdate();
    //}

}
