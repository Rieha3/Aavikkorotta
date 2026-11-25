using UnityEngine;

public class IdleSpot : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.deepPink;
        Gizmos.DrawSphere(transform.position, 0.4f);

    }
}
