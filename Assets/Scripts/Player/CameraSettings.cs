using UnityEngine;

public class CameraSettings : MonoBehaviour
{
    private Camera _camera;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform headTransform;
    [SerializeField] private float origYpos;
    [SerializeField] private float offsetYpos;
    [SerializeField] private float offsetZpos;

    [SerializeField] private float crouchYpos;

    private void Awake()
    {
        _camera = Camera.main;
    }

    private void FixedUpdate()
    {
        if (_camera != null && headTransform != null)
        {
            _camera.gameObject.transform.position = new Vector3(headTransform.position.x, playerTransform.position.y + offsetYpos, headTransform.position.z);
        }
    }
}