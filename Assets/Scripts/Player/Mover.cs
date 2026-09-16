using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class Mover : MonoBehaviour
{
    private CharacterController characterController;
    private PlayerState playerState;
    private Animator animator;


    [SerializeField] private float targetGravity = 20.0f;
    [SerializeField] private float currentGravity = 20.0f;
    [SerializeField] private float groundedGravity = -2.0f;


    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private FloatEventChannelSO onEdgeDetectedOnHangingEvent;
    [SerializeField] private FloatEventChannelSO onChangePlayerSpeedEvent;

    [SerializeField] private Vector3 moveVector = Vector3.zero;


    private List<Vector3> moveVectorList = new List<Vector3>();



    private void OnEnable()
    {
        
    }
    private void OnDisable()
    {
        
    }

    private void Start()
    {
        characterController = GetComponent<CharacterController>();
        playerState = GetComponent<PlayerState>();
        animator = GetComponent<Animator>();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void Move()
    {
        //Vector3 finalMove = moveVector;

        //animator.SetFloat("Speed", currentMoveSpeed);

        //Vector3 forward = transform.TransformDirection(Vector3.forward);
        //Vector3 right = transform.TransformDirection(Vector3.right);

        //float oldY = moveDirection.y;

        //moveDirection = (forward * moveVector.y + right * moveVector.x) * currentMoveSpeed;


        //characterController.Move(finalMove);
    }

}
