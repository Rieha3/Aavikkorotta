using UnityEngine;

public class CameraLockHead : MonoBehaviour
{
    private Camera _camera;
    [SerializeField] private Transform neckRotatePoint;
    [SerializeField] private Transform neckLookPoint;


    private void Start()
    {
        _camera = Camera.main;
    }
    private void FixedUpdate()
    {
        if(_camera != null)
        {
            neckRotatePoint.transform.LookAt(neckLookPoint);
        }
    }
}
