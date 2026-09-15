using Unity.Cinemachine;
using UnityEngine;

public class CameraLockHead : MonoBehaviour
{
    private CinemachineCamera _camera;
    [SerializeField] private Transform neckRotatePoint;
    [SerializeField] private Transform neckLookPoint;


    private void Start()
    {
        // TEMPORARY
        _camera = FindAnyObjectByType<CinemachineCamera>();
    }
    private void FixedUpdate()
    {
        //if(_camera != null)
        //{
        //    neckRotatePoint.transform.LookAt(neckLookPoint);
        //}
    }
}
