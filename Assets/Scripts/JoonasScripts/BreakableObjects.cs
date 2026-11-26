using Unity.Cinemachine;
using UnityEngine;

public class BreakableObjects : MonoBehaviour
{
    [SerializeField] GameObject breakable; // slot where you place the prefab of the broken object
    public float breakForce; // force that you can adjust on how strong you want the break effect to be
    private float breakMin = 10f;
    private float breakMax = 200f;
    private float verticalBreakForce = 100f;

    private Vector3 playerPos = Vector3.zero;

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerPos = other.transform.position; // get playerPos for the math stuff below

            BreakTheObject(); // runs the BreakTheObject below
        }
    }

    public void BreakTheObject()
    {
        GameObject brea = Instantiate(breakable, transform.position, transform.rotation); // spawns the broken version of the object to the transform location of the intact one

        // the method below gets all the rigidbodies of the broken objects pieces, adds force to them and makes the pieces fly in different directions
        foreach (Rigidbody rb in brea.GetComponentsInChildren<Rigidbody>()) 
        {
            float random = Random.Range(breakMin, breakMax); // add randomization to each shards breakforce
            Vector3 force = (rb.transform.position + playerPos).normalized * random + Vector3.up * verticalBreakForce; // Vector math stuff for the force
            rb.AddForce(force); // Add force to the pieces
        }
        Destroy(gameObject); // removes the intact version of the object upon breaking
    }
}
