using UnityEngine;

public class BoomGrabPoint : MonoBehaviour
{
    [SerializeField] Transform hangPoint;

    private PlayerController grabbedPlayer;
    private CharacterController characterController;

    void OnTriggerEnter(Collider other)
    {
        if (grabbedPlayer != null)
            return;

        PlayerController player = other.GetComponent<PlayerController>();

        if (player == null)
            return;

        CharacterController controller =
            other.GetComponent<CharacterController>();

        if (controller == null)
            return;

        grabbedPlayer = player;
        characterController = controller;

        // Pelaajan oma liike pois tarttumisen ajaksi
        grabbedPlayer.enabled = false;
    }

    void LateUpdate()
    {
        if (grabbedPlayer == null)
            return;

        Vector3 targetPosition =
            hangPoint != null ? hangPoint.position : transform.position;

        // CharacterController siirtää pelaajan GrabPointin mukana.
        Vector3 movement =
            targetPosition - grabbedPlayer.transform.position;

        characterController.Move(movement);
    }
}