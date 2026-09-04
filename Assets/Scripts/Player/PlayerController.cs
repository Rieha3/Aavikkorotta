using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 5.5f;
    [SerializeField] private float runSpeed = 9.0f;

    [SerializeField] private float JumpForce = 8.0f;
    [SerializeField] private float gravity = 20.0f;
    [SerializeField] private float groundedGravity = -2.0f;

    private CharacterController characterController;

    private InputAction moveInput;
    private InputAction runInput;
    private InputAction jumpInput;

    private bool jumped = false;

    private float currentMoveSpeed = 0.0f;
    private Vector3 moveDirection = Vector3.zero;


     void Start()
    {
        characterController = GetComponent<CharacterController>();

        moveInput = InputSystem.actions["move"];
        runInput = InputSystem.actions["Sprint"];
        jumpInput = InputSystem.actions["jump"];
        jumpInput.started += Jumped;

        currentMoveSpeed = walkSpeed;
    }

    private void OnDestroy()
    {
        jumpInput.started -= Jumped;
    }

    void FixedUpdate()
    {
        Vector2 moveVector = moveInput.ReadValue<Vector2>();
        currentMoveSpeed = runInput.IsPressed() ? runSpeed : walkSpeed;
        HandleMovement(moveVector);
    }

    private void HandleMovement(Vector2 moveVector)
    {
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);

        float oldY = moveDirection.y;

        moveDirection = (forward * moveVector.y + right * moveVector.x) * currentMoveSpeed;

        if (characterController.isGrounded)
        {
            moveDirection.y = jumped ? JumpForce : groundedGravity;
            jumped = false;
        }
        else
        {
            moveDirection.y = oldY - gravity * Time.deltaTime;
            jumped = false;
        }
        characterController.Move(moveDirection * Time.deltaTime);
    }

    private void Jumped(InputAction.CallbackContext context)
    {
        if (characterController.isGrounded)
        {
            jumped = true;
        }
    }
}