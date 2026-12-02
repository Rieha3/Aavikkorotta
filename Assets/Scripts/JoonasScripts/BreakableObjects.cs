using Unity.Cinemachine;
using UnityEngine;

public class BreakableObjects : MonoBehaviour
{
    [SerializeField] GameObject breakable; // slot where you place the prefab of the broken object
    public float breakMin = 10f;
    public float breakMax = 200f;
    public float verticalBreakForce = 100f;

    private bool isBroken = false;


    public void BreakTheObject(Vector3 playerPos)
    {
        if(isBroken) return;

        GameObject brea = Instantiate(breakable, transform.position, transform.rotation); // spawns the broken version of the object to the transform location of the intact one

        // the method below gets all the rigidbodies of the broken objects pieces, adds force to them and makes the pieces fly in different directions
        foreach (Rigidbody rb in brea.GetComponentsInChildren<Rigidbody>()) 
        {
            float random = Random.Range(breakMin, breakMax); // add randomization to each shards breakforce
            Vector3 force = (rb.transform.position + playerPos).normalized * random + Vector3.up * verticalBreakForce; // Vector math stuff for the force
            rb.AddForce(force, ForceMode.Impulse); // Add force to the pieces
        }
        isBroken = true;
        Destroy(gameObject); // removes the intact version of the object upon breaking
    }
}
