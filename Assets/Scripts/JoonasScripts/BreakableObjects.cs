using TreeEditor;
using Unity.Cinemachine;
using UnityEngine;

public class BreakableObjects : MonoBehaviour
{
    [SerializeField] GameObject breakable; // slot where you place the prefab of the broken object
    public float breakForce; // force that you can adjust on how strong you want the break effect to be

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            BreakTheObject(); // runs the BreakTheObject below
        }
    }

    public void BreakTheObject()
    {
        GameObject brea = Instantiate(breakable, transform.position, transform.rotation); // spawns the broken version of the object to the transform location of the intact one

        // the method below gets all the rigidbodies of the broken objects pieces, adds force to them and makes the pieces fly in different directions
        foreach (Rigidbody rb in brea.GetComponentsInChildren<Rigidbody>()) 
        {
            Vector3 force = (rb.transform.position - transform.position).normalized * breakForce;
            rb.AddForce(force);
        }
        Destroy(gameObject); // removes the intact version of the object upon breaking
    }
}
