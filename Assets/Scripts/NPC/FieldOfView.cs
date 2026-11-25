using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

public class FieldOfView : MonoBehaviour
{

    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform viewPointTransform;
    [SerializeField] private float viewRadius;

    [SerializeField][UnityEngine.Range(0, 360)] private float angle;

    [SerializeField] private LayerMask playerMask;
    [SerializeField] private LayerMask blockingMask;

    [field: SerializeField] public bool CanSeePlayer { get; private set; } = false;


    private void OnEnable()
    {
        StartCoroutine(FOV_Routine());
    }

    void Start()
    {
        playerTransform = GameObject.FindAnyObjectByType<PlayerController>().transform;
    }

    private IEnumerator FOV_Routine()
    {
        WaitForSeconds wait = new(0.2f);

        while (true)
        {
            yield return wait;
            FieldOfViewCheck();
        }
    }

    private void FieldOfViewCheck()
    {
        Collider[] rangeChecks = Physics.OverlapSphere(viewPointTransform.position, viewRadius, playerMask);

        if (rangeChecks.Length != 0)
        {
            Transform player = rangeChecks[0].transform;
            Vector3 directionToTarget = (player.position - viewPointTransform.position + new Vector3(0, 1, 0)).normalized;

            if (Vector3.Angle(transform.forward, directionToTarget) < angle / 2)
            {
                float distanceToTarget = Vector3.Distance(viewPointTransform.position, player.position);

                if (!Physics.Raycast(viewPointTransform.position, directionToTarget, distanceToTarget, blockingMask))
                {
                    CanSeePlayer = true;
                }
                else
                {
                    CanSeePlayer = false;
                }
            }
            else
            {
                CanSeePlayer = false;
            }
        }
        else if (CanSeePlayer)
            CanSeePlayer = false;
    }

    private Vector3 DirectionFromAngle(float eulerY, float angleInDegrees)
    {
        angleInDegrees += eulerY;

        return new Vector3(Mathf.Sin(angleInDegrees * Mathf.Deg2Rad), 0, Mathf.Cos(angleInDegrees * Mathf.Deg2Rad));
    }
    public void ResetFOV()
    {
        CanSeePlayer = false;
    }

    private void OnDrawGizmos()
    {
        if (playerTransform == null)
            return;

        if(CanSeePlayer)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(viewPointTransform.position, playerTransform.position + new Vector3(0, 1, 0));

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(viewPointTransform.position, viewRadius);
        }
        else
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(viewPointTransform.position, viewRadius);
        }


        Vector3 viewAngle01 = DirectionFromAngle(viewPointTransform.eulerAngles.y, -angle / 2);
        Vector3 viewAngle02 = DirectionFromAngle(viewPointTransform.eulerAngles.y,  angle / 2);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(viewPointTransform.position, viewPointTransform.position + viewAngle01 * viewRadius);
        Gizmos.DrawLine(viewPointTransform.position, viewPointTransform.position + viewAngle02 * viewRadius);


    }
}
