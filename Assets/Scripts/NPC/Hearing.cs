using System.Collections;
using UnityEngine;

public class Hearing : MonoBehaviour
{

    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform hearPointTransform;
    [SerializeField] private float hearingRadius;
    [SerializeField] private LayerMask playerMask;
    public Vector3 lastNoiseLocation = Vector3.zero;
    [SerializeField] private float cooldownTime = 10f;
    private float timer = 0;

    [field: SerializeField] public bool CanHearPlayer { get; private set; } = false;


    void Start()
    {
        playerTransform = GameObject.FindAnyObjectByType<PlayerController>().transform;



        //StartCoroutine(Hearing_Routine());
    }

    private void Update()
    {
        if(timer >= cooldownTime)
        {
            CanHearPlayer = false;
            return;
        }
        timer += Time.deltaTime;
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

        //Collider[] rangeChecks = Physics.OverlapSphere(hearPointTransform.position, hearingRadius, playerMask);


        //if (rangeChecks.Length != 0)
        //{
        //    CanHearPlayer = true;
        //}
        //else
        //    CanHearPlayer = false;
    }

    public void PlayerHeard(AudioSource src)
    {
        float distance = Vector3.Distance(src.transform.position, transform.position);
        Vector3 direction = (src.transform.position - transform.position).normalized;

        lastNoiseLocation = new Vector3(playerTransform.position.x, playerTransform.position.y, playerTransform.position.z);

        HearPlayer();
        Debug.Log($"HEARING GUARD: {distance} DIRECTION: {direction}");
    }

    private void HearPlayer()
    {
        CanHearPlayer = true;
        timer = 0;
    }

    private void OnDrawGizmos()
    {

        //if (CanHearPlayer)
        //{
        //    Gizmos.color = Color.green;
        //    Gizmos.DrawWireSphere(hearPointTransform.position, hearingRadius);
        //}
        //else
        //{
        //    Gizmos.color = Color.red;
        //    Gizmos.DrawWireSphere(hearPointTransform.position, hearingRadius);
        //}
    }
}
