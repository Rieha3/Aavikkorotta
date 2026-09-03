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

    void Start()
    {
        originalScale = transform.localScale;
    }

    private void OnCollisionEnter(Collision collision)
    {
        Rigidbody playerRb = collision.rigidbody;

        if (playerRb == null)
            return;

        Vector3 incomingVelocity = playerRb.linearVelocity;

        Vector3 trampolineNormal = transform.up;

        Vector3 outgoingVelocity =
            Vector3.Reflect(incomingVelocity, trampolineNormal);

        playerRb.linearVelocity =
            outgoingVelocity * bounceMultiplier;

        if (bounceAnimation != null)
            StopCoroutine(bounceAnimation);

        bounceAnimation = StartCoroutine(AnimateBounce());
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
