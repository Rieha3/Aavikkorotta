using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class T2PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float acceleration = 30f;

    private Rigidbody rb;
    private Vector2 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        moveInput = Vector2.zero;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.leftArrowKey.isPressed)
            moveInput.x -= 1f;

        if (Keyboard.current.rightArrowKey.isPressed)
            moveInput.x += 1f;

        if (Keyboard.current.downArrowKey.isPressed)
            moveInput.y -= 1f;

        if (Keyboard.current.upArrowKey.isPressed)
            moveInput.y += 1f;

        // Estää viistoon liikkumisen olemasta nopeampaa.
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
    }

    void FixedUpdate()
    {
        Vector3 targetVelocity =
            new Vector3(moveInput.x, 0f, moveInput.y) * moveSpeed;

        Vector3 currentVelocity = rb.linearVelocity;

        Vector3 horizontalVelocity =
            new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        Vector3 velocityChange =
            targetVelocity - horizontalVelocity;

        velocityChange = Vector3.ClampMagnitude(
            velocityChange,
            acceleration * Time.fixedDeltaTime
        );

        rb.AddForce(
            velocityChange,
            ForceMode.VelocityChange
        );
    }
}