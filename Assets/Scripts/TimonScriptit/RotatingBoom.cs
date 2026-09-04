using UnityEngine;

public class RotatingBoom : MonoBehaviour
{
    [SerializeField] float rotationSpeed = 45f;

    [Header("Local rotation axis")]
    [SerializeField] Vector3 rotationAxis = Vector3.up;

    void Update()
    {
        transform.Rotate(
            rotationAxis.normalized,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );
    }
}
