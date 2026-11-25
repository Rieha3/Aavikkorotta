using System.IO;
using UnityEngine;
using UnityEngine.AI;

public class MoveToArea : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;
    private VendingSpot vending = null;
    private bool isTurning = false;


    private float failSafeTime = 45f;
    private float failSafeTimer = 0;

    public MoveToArea(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        agent.speed = civilian.WalkSpeed;
        agent.isStopped = false;

        if (civilian.CurrentVendingSpot == null)
        {
            failSafeTimer = 0;
            return Node.Status.Failure;
        }

        if (!agent.pathPending && agent.remainingDistance < 3.5f && civilian.CurrentVendingSpot.hasCustomer)
        {
            agent.isStopped = true;
            failSafeTimer = 0;
            return Node.Status.Failure;
        }
        if (civilian.CivilianType == ECivilianType.Vendor)
        {
            Tools.SetMoveDestination(agent, civilian.CurrentVendingSpot.transform.position);
        }

        else if (civilian.CivilianType == ECivilianType.Civilian)
        {
            Tools.SetMoveDestination(agent, civilian.CurrentVendingSpot.CustomerSpot.transform.position);
            if (civilian.HasGreetTarget && civilian.CurrentVendingSpot == null)
            {
                failSafeTimer = 0;
                return Node.Status.Failure;
            }
        }

        // WTF FIX MULTI CROSS REFERENCES
        if (isTurning)
        {
            // Make a better lerp turn or smth
            if(civilian.CurrentVendingSpot.transform.TryGetComponent<VendingSpot>(out VendingSpot vendingSpot))
            {
                vending = vendingSpot;
                if(civilian.CivilianType == ECivilianType.Civilian)
                {
                    civilian.RandomizeSocialInteraction();
                    civilian.transform.rotation = Quaternion.LookRotation(vending.CustomerSpot.transform.forward, Vector3.up);
                    vending.hasCustomer = true;
                }
                else if(civilian.CivilianType == ECivilianType.Vendor)
                {
                    civilian.transform.rotation = Quaternion.LookRotation(vending.transform.forward, Vector3.up);
                    vending.hasVendor = true;
                }
            }
            civilian.animator.SetBool("isWalking", false);
            civilian.animator.SetBool("isLoitering", true);
            isTurning = false;
            failSafeTimer = 0;
            return Node.Status.Success;
        }

        if (!agent.pathPending && agent.remainingDistance < 0.3f && !isTurning)
        {
            isTurning = true;
            return Node.Status.Running;
        }
        else if(agent.path.status == NavMeshPathStatus.PathInvalid)
        {
            Debug.Log("MOVE TO AREA: Invalid Path!");
            failSafeTimer = 0;
            isTurning = false;
            return Node.Status.Failure;
        }
        if(failSafeTimer < failSafeTime)
        {
            failSafeTimer += Time.deltaTime;
            if(failSafeTimer > failSafeTime)
            {
                failSafeTimer = 0;
                isTurning = false;
                return Node.Status.Failure;
            }
        }
        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
