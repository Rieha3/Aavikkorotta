using Unity.VisualScripting;
using UnityEngine;

public class RotateObject : MonoBehaviour
{
    [SerializeField] private Transform targetToRotate;
    [SerializeField] private Transform pointToRotateTowards
        ;
    [SerializeField] private float rotateSpeed;
    private void FixedUpdate()
    {
        LerpRotation(pointToRotateTowards);
    }


    private void LerpRotation(Transform targetTransform)
    {
        if (targetTransform == null)
            return;

        Vector3 lookPoint = targetTransform.position;
        Quaternion lookOnLook = Quaternion.LookRotation(lookPoint - targetToRotate.transform.position, Vector3.up);

        if (targetToRotate.transform.rotation == lookOnLook)
            return;


        //Quaternion lookOnLook2 = Quaternion.LookRotation(targetTransform.position - playerHeadRotationPoint.transform.position);

        targetToRotate.transform.rotation = Quaternion.Slerp(targetToRotate.transform.rotation, lookOnLook, Time.deltaTime * rotateSpeed);
        //playerHeadRotationPoint.transform.rotation = Quaternion.Slerp(playerHeadRotationPoint.transform.rotation, lookOnLook2, Time.deltaTime * lerpSpeed);
    }
}
