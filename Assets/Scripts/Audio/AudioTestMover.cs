using UnityEngine;

public class AudioTestMover : MonoBehaviour
{
    // Movement speed in world units per second.
    public float moveSpeed = 3f;

    // Optional lifetime for testing what happens when
    // a moving audio target is destroyed during playback.
    public float destroyAfterSeconds = 0f;

    private void Start()
    {
        // If a test lifetime has been set, destroy this GameObject
        // after the specified number of seconds.
        if (destroyAfterSeconds > 0f)
        {
            Destroy(gameObject, destroyAfterSeconds);
        }
    }

    private void Update()
    {
        // Moves the test object continuously along the X-axis.
        transform.position += Vector3.right * moveSpeed * Time.deltaTime;
    }
}
