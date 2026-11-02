using UnityEngine;

public class LockRotation : MonoBehaviour
{
    [SerializeField] private bool lockXAxis;
    [SerializeField] private bool lockYAxis;
    [SerializeField] private bool lockZAxis;


    [SerializeField] private bool lockRotation;

    private void Update()
    {


        //transform.rotation = Quaternion.Euler(transform.rotation, )
    }
}
