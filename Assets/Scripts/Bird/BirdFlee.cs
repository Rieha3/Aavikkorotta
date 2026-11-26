using System.Collections;
using UnityEngine;

public class BirdFleeNatural : MonoBehaviour
{
    [Header("Detection")]

    [Tooltip("Player tag that triggers the bird.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Direction Variation")]

    [Tooltip("How much the flee direction can turn sideways away from the base " +
             "'away from player' direction, in degrees. Important for FPS parkour games " +
             "where the player is almost always ahead of the bird - without this, all " +
             "birds would flee in nearly the same direction. Try 60-90 for a lot of spread.")]
    [SerializeField] private float horizontalScatterAngle = 70f;

    [Tooltip("Minimum climb angle away from horizontal, in degrees (0 = flies off sideways, " +
             "90 = flies straight up).")]
    [SerializeField] private float minClimbAngle = 15f;

    [Tooltip("Maximum climb angle away from horizontal, in degrees.")]
    [SerializeField] private float maxClimbAngle = 70f;

    [Header("Takeoff")]

    [Tooltip("Initial speed when fleeing.")]
    [SerializeField] private float takeoffSpeed = 6f;

    [Tooltip("Acceleration during flight.")]
    [SerializeField] private float acceleration = 4f;

    [Tooltip("Maximum speed.")]
    [SerializeField] private float maxSpeed = 12f;

    [Tooltip("Extra lift during takeoff.")]
    [SerializeField] private float climbForce = 3f;

    [Header("Wandering")]

    [Tooltip("How long the bird wanders before deciding what to do next.")]
    [SerializeField] private float wanderTime = 8f;

    [Tooltip("How far the bird can drift from its current direction.")]
    [SerializeField] private float wanderStrength = 4f;

    [Tooltip("How quickly the flight path changes.")]
    [SerializeField] private float wanderFrequency = 2f;

    [Tooltip("Extra vertical movement while flying.")]
    [SerializeField] private float altitudeVariation = 2f;

    [Header("Turning")]

    [Tooltip("How quickly the bird turns toward its flight direction.")]
    [SerializeField] private float turnSpeed = 4f;

    [Tooltip("How much the bird banks during turns.")]
    [SerializeField] private float bankAngle = 35f;

    [Header("Return")]

    [Tooltip("Chance that bird returns after fleeing.")]
    [Range(0f, 1f)]
    [SerializeField] private float returnChance = 0.5f;

    [Tooltip("How close to the original perch the bird may land.")]
    [SerializeField] private float landingRadius = 2f;

    [Tooltip("Speed multiplier during return flight.")]
    [SerializeField] private float returnSpeedMultiplier = 0.8f;

    [Header("Permanent Escape")]

    [Tooltip("Hide bird if it leaves permanently.")]
    [SerializeField] private bool disableIfGone = true;

    [Header("Animation")]

    [Tooltip("Animator component on the child bird model. Leave empty if you don't have animations set up yet.")]
    [SerializeField] private Animator animator;

    [Tooltip("Name of the Animator trigger fired the moment the bird starts fleeing")]
    [SerializeField] private string fleeTriggerName = "Flee";

    [Tooltip("Name of the Animator trigger fired when the bird lands back on its perch")]
    [SerializeField] private string landTriggerName = "Land";

    [Header("Debug")]

    [Tooltip("Print the chosen flee direction to the Console every time the bird flees.")]
    [SerializeField] private bool showDebugLogs = true;

    private bool busy;

    private Vector3 perchPosition;
    private Quaternion perchRotation;

    private float seedA;
    private float seedB;
    private float seedC;

    private void Awake()
    {
        perchPosition = transform.position;
        perchRotation = transform.rotation;

        seedA = Random.Range(0f, 1000f);
        seedB = Random.Range(0f, 1000f);
        seedC = Random.Range(0f, 1000f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (busy)
            return;

        if (other.CompareTag(playerTag))
        {
            StartCoroutine(FleeRoutine(other.transform.position));
        }
    }

    // Works out which way this bird flees. Starts from "away from the player",
    // then adds a random sideways turn and a random climb angle so that birds
    // sitting in a row (e.g. along a zipline, all roughly ahead of the player)
    // still scatter in different directions instead of all fleeing forward.
    private Vector3 CalculateFleeDirection(Vector3 playerPosition)
    {
        Vector3 awayFromPlayer = transform.position - playerPosition;
        awayFromPlayer.y = 0f;

        // If the bird is directly above/below the player, awayFromPlayer would be
        // a zero vector - fall back to a random horizontal direction in that case
        if (awayFromPlayer.sqrMagnitude < 0.01f)
        {
            awayFromPlayer = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        }
        awayFromPlayer.Normalize();

        // Turn the base direction randomly to the side (left/right variety)
        float randomYaw = Random.Range(-horizontalScatterAngle, horizontalScatterAngle);
        Quaternion yawRotation = Quaternion.Euler(0f, randomYaw, 0f);
        Vector3 scatteredDirection = yawRotation * awayFromPlayer;

        // Tilt the direction upward by a random climb angle (steep vs. shallow)
        float randomClimb = Random.Range(minClimbAngle, maxClimbAngle);
        Vector3 pitchAxis = Vector3.Cross(scatteredDirection, Vector3.up);
        Quaternion pitchRotation = Quaternion.AngleAxis(randomClimb, pitchAxis);
        Vector3 finalDirection = pitchRotation * scatteredDirection;

        return finalDirection.normalized;
    }

    private IEnumerator FleeRoutine(Vector3 playerPosition)
    {
        busy = true;

        Vector3 direction = CalculateFleeDirection(playerPosition);

        if (animator != null)
        {
            animator.SetTrigger(fleeTriggerName);
        }


        if (showDebugLogs)
        {
            //Debug.Log($"[{gameObject.name}] Fleeing in direction {direction}");
        }

        yield return StartCoroutine(
            WanderFlight(direction));

        bool shouldReturn =
            Random.value < returnChance;

        if (shouldReturn)
        {
            Vector3 landingPosition =
                perchPosition +
                Random.insideUnitSphere * landingRadius;

            landingPosition.y =
                perchPosition.y;

            yield return StartCoroutine(
                ReturnFlight(landingPosition));

            transform.rotation =
                perchRotation;

            if (animator != null)
            {
                animator.SetTrigger(landTriggerName);
            }

            busy = false;
        }
        else
        {
            if (disableIfGone)
            {
                gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator WanderFlight(Vector3 direction)
    {
        float timer = 0f;

        Vector3 velocity =
            direction * takeoffSpeed;

        while (timer < wanderTime)
        {
            float noiseTime =
                Time.time * wanderFrequency;

            Vector3 wander =
                new Vector3(
                    Mathf.PerlinNoise(seedA, noiseTime) - 0.5f,
                    (Mathf.PerlinNoise(seedB, noiseTime) - 0.5f) *
                    altitudeVariation,
                    Mathf.PerlinNoise(seedC, noiseTime) - 0.5f);

            velocity +=
                direction *
                acceleration *
                Time.deltaTime;

            velocity +=
                wander *
                wanderStrength *
                Time.deltaTime;

            if (timer < 1.5f)
            {
                velocity +=
                    Vector3.up *
                    climbForce *
                    Time.deltaTime;
            }

            velocity =
                Vector3.ClampMagnitude(
                    velocity,
                    maxSpeed);

            transform.position +=
                velocity *
                Time.deltaTime;

            UpdateRotation(velocity);

            timer += Time.deltaTime;

            yield return null;
        }
    }

    private IEnumerator ReturnFlight(Vector3 target)
    {
        Vector3 velocity = Vector3.zero;

        while (Vector3.Distance(transform.position, target) > 0.5f)
        {
            Vector3 desiredDirection =
                (target - transform.position).normalized;

            Vector3 wander =
                Random.insideUnitSphere * 0.5f;

            velocity +=
                (desiredDirection + wander) *
                acceleration *
                returnSpeedMultiplier *
                Time.deltaTime;

            velocity =
                Vector3.ClampMagnitude(
                    velocity,
                    maxSpeed);

            transform.position +=
                velocity *
                Time.deltaTime;

            UpdateRotation(velocity);

            yield return null;
        }

        transform.position = target;
    }

    private void UpdateRotation(Vector3 velocity)
    {
        if (velocity.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                velocity.normalized,
                Vector3.up);

        Vector3 localVelocity =
            transform.InverseTransformDirection(
                velocity.normalized);

        float bank =
            -localVelocity.x * bankAngle;

        targetRotation *=
            Quaternion.Euler(
                0f,
                0f,
                bank);

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime);
    }
}
