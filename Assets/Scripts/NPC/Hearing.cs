using System.Collections;
using UnityEngine;

public class Hearing : MonoBehaviour
{

    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform hearPointTransform;
    [SerializeField] private float hearingRadius;
    [SerializeField] private LayerMask playerMask;

    public Vector3 lastNoiseLocation = Vector3.zero;



    [field: SerializeField] public bool CanHearPlayer { get; private set; } = false;


    void Start()
    {
        playerTransform = GameObject.FindAnyObjectByType<PlayerController>().transform;
        StartCoroutine(Hearing_Routine());
    }

    private IEnumerator Hearing_Routine()
    {
        WaitForSeconds wait = new(0.2f);

        while (true)
        {
            yield return wait;
            HearPlayerCheck();
        }
    }
    private void HearPlayerCheck()
    {

        Collider[] rangeChecks = Physics.OverlapSphere(hearPointTransform.position, hearingRadius, playerMask);


        if (rangeChecks.Length != 0)
        {
            CanHearPlayer = true;
        }
        else
            CanHearPlayer = false;
    }

    public void PlayerHeard(AudioSource src)
    {
        float distance = Vector3.Distance(src.transform.position, transform.position);

        Vector3 direction = (src.transform.position - transform.position).normalized;


        lastNoiseLocation = src.transform.position;

        Debug.Log($"HEARING GUARD: {distance} DIRECTION: {direction}");
    }
    private void OnDrawGizmos()
    {

        if (CanHearPlayer)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(hearPointTransform.position, hearingRadius);
        }
        else
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(hearPointTransform.position, hearingRadius);
        }
    }
}
