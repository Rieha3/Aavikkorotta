using UnityEngine;

public class ObjectCulling : MonoBehaviour
{
    [SerializeField] private float distance = 200f;
    [SerializeField] private bool showRadius = true;

    private void Start()
    {
        Camera cam = Camera.main;
        float[] distances = new float[32];   // one slot per layer
        distances[LayerMask.NameToLayer("Default")] = distance;

        cam.layerCullDistances = distances;
        cam.layerCullSpherical = true;       // measure distance as a sphere, so things don't pop when you turn your head
    }

    private void OnDrawGizmos()
    {
        if (showRadius)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, distance);
        }
    }
}
