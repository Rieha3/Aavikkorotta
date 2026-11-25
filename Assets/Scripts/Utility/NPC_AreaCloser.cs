using System.Collections.Generic;
using UnityEngine;

public class NPC_AreaCloser : MonoBehaviour
{
    [SerializeField] private NPC_Area[] nPC_Areas;
    [SerializeField] private float closeDistance = 666f;
    [SerializeField] private bool showRadius = true;

    private float timer = 0;
    private float updateTime = 2;

    private void Start()
    {
        nPC_Areas = FindObjectsByType<NPC_Area>(FindObjectsInactive.Include);
    }


    private void FixedUpdate()
    {
        if (timer < updateTime)
        {
            timer += Time.deltaTime;
        }
        else
        {
            foreach (var area in nPC_Areas)
            {
                if(Vector3.Distance(area.transform.position, transform.position) > closeDistance && area.transform.parent.gameObject.activeSelf)
                {
                    area.transform.parent.gameObject.SetActive(false);
                }
                else if(Vector3.Distance(area.transform.position, transform.position) < closeDistance && !area.transform.parent.gameObject.activeSelf)
                {
                    area.transform.parent.gameObject.SetActive(true);
                }
            }
            timer = 0;
        }
    }

    private void OnDrawGizmos()
    {
        if(showRadius)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, closeDistance);
        }
    }
}
