using UnityEngine;

public class DestroyFragments : MonoBehaviour
{
    // This script is just for despawning the breakable object fragments after set amount of time has been reached
    private float timer;
    public float lifetime;

    void Update()
    {
        timer += Time.deltaTime;

        if (timer > lifetime)
        {
            Destroy(gameObject);
        }
    }
}
