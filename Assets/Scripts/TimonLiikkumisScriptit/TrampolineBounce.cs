using System.Collections;
using UnityEngine;

public class TrampolineBounce : MonoBehaviour
{
    [SerializeField] float bounceMultiplier = 1f;

    [Header("Visual bounce")]
    [SerializeField] float squashAmount = 0.35f;
    [SerializeField] float squashTime = 0.08f;
    [SerializeField] float returnTime = 0.12f;

    private Vector3 originalScale;
    private Coroutine bounceAnimation;
    private bool bouncingPlayer = false;

    void Start()
    {
        originalScale = transform.localScale;
    }

    private void OnTriggerEnter(Collider other)
    {
        CharacterController controller =
            other.GetComponent<CharacterController>();

        if (controller == null || bouncingPlayer)
            return;

        Vector3 incomingVelocity = controller.velocity;

        // Trampoliinin pinnasta ulospäin
        Vector3 normal = transform.up;

        // Peilataan tulonopeus pinnan suhteen
        Vector3 outgoingVelocity =
            Vector3.Reflect(incomingVelocity, normal)
            * bounceMultiplier;

        PlayerController playerController =
            other.GetComponent<PlayerController>();

        StartCoroutine(
            BouncePlayer(
                controller,
                playerController,
                outgoingVelocity
            )
        );

        if (bounceAnimation != null)
            StopCoroutine(bounceAnimation);

        bounceAnimation = StartCoroutine(AnimateBounce());
    }

    IEnumerator BouncePlayer(
        CharacterController controller,
        PlayerController playerController,
        Vector3 velocity)
    {
        bouncingPlayer = true;

        // Estetään alkuperäistä PlayerControlleria
        // kirjoittamasta liikettä päälle pompussa.
        if (playerController != null)
            playerController.enabled = false;

        float elapsed = 0f;

        while (elapsed < 2f)
        {
            controller.Move(velocity * Time.deltaTime);

            velocity += Physics.gravity * Time.deltaTime;

            elapsed += Time.deltaTime;

            // Lopetetaan, kun pelaaja on jälleen maassa
            // ensimmäisen lentovaiheen jälkeen.
            if (elapsed > 0.2f &&
                controller.isGrounded &&
                velocity.y <= 0f)
            {
                break;
            }

            yield return null;
        }

        if (playerController != null)
            playerController.enabled = true;

        bouncingPlayer = false;
    }

    IEnumerator AnimateBounce()
    {
        Vector3 squashedScale = new Vector3(
            originalScale.x,
            originalScale.y * squashAmount,
            originalScale.z
        );

        float t = 0f;

        while (t < squashTime)
        {
            t += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                originalScale,
                squashedScale,
                t / squashTime
            );

            yield return null;
        }

        t = 0f;

        while (t < returnTime)
        {
            t += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                squashedScale,
                originalScale,
                t / returnTime
            );

            yield return null;
        }

        transform.localScale = originalScale;
    }
}