using UnityEngine;
using UnityEngine.AI;

public class FleeStrategy : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;

    private float fleeDistance = 5f;

    public FleeStrategy(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        if (civilian.GetState() == NPC_State.Alert)
        {
            Vector3 playerDirection = (civilian.Player.position - civilian.transform.position).normalized;
            Vector3 fleeDestination = civilian.transform.position + (-playerDirection * fleeDistance);

            agent.speed = civilian.RunSpeed;
            agent.isStopped = false;
            Tools.SetMoveDestination(agent, fleeDestination);
            civilian.animator.SetBool("isWalking", true);

            if(civilian.CivilianType == ECivilianType.Civilian && civilian.CurrentVendingSpot != null)
            {
                civilian.CurrentVendingSpot.hasReservation = false;
                civilian.CurrentVendingSpot.vendingInProcess = false;
                civilian.ResetVendingSpot();
            }
            else if (civilian.CivilianType == ECivilianType.Vendor && civilian.CurrentVendingSpot != null)
            {
                civilian.CurrentVendingSpot.hasVendor = false;
                civilian.CurrentVendingSpot.vendingInProcess = false;
            }

            return Node.Status.Running;
        }
        else
            return Node.Status.Success;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
