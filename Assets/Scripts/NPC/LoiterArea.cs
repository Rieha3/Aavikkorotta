using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class LoiterArea : MonoBehaviour, IArea
{
    [SerializeField] private float radius;
    [field: SerializeField] public List<Transform> AvailableVendorAreas { get; private set; } = new List<Transform>();
    [SerializeField] private bool hideGizmos = false;
    public Vector3 GetRandomPoint()
    {
        Vector2 startPoint = new(transform.position.x, transform.position.z);
        Vector2 rnd = startPoint + Random.insideUnitCircle * radius;
        Vector3 rnd3D = new(rnd.x, transform.position.y, rnd.y);

        return rnd3D;
    }

    public Transform GetTransform()
    {
        return transform;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
