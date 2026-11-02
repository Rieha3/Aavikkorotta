using TreeEditor;
using Unity.Cinemachine;
using UnityEngine;

public class BreakableObjects : MonoBehaviour
{
    [SerializeField] GameObject breakable;
    public float breakForce;

    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            BreakTheObject();
        }
    }

    public void BreakTheObject()
    {
        GameObject brea = Instantiate(breakable, transform.position, transform.rotation);

        foreach (Rigidbody rb in brea.GetComponentsInChildren<Rigidbody>()) 
        {
            Vector3 force = (rb.transform.position - transform.position).normalized * breakForce;
            rb.AddForce(force);
        }
        Destroy(gameObject);
    }
}
