using System;
using UnityEngine;

public class Zipline : MonoBehaviour
{
    private LineRenderer lineRenderer;

    [SerializeField] public Transform startTransform;
    [SerializeField] public Transform targetTransform; // targetted zipline that player will slide towards


    public Vector3 GetDirection()
    {
        return (targetTransform.position - startTransform.position).normalized;
    }
    public float GetStartHeight()
    {
        Vector3 desiredPos = Vector3.Lerp(startTransform.position, targetTransform.position, 0);
        float height = desiredPos.y;
        return height;
    }
    public Vector3 GetStartPosition()
    {
        return Vector3.Lerp(startTransform.position, targetTransform.position, 0);
    }
}
