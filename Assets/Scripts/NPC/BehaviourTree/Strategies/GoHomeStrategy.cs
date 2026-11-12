using UnityEngine;
using UnityEngine.AI;

public class GoHomeStrategy : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;

    public GoHomeStrategy(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        if(!agent.isOnNavMesh)
        {
            return Node.Status.Failure;
        }
        Tools.SetMoveDestination(agent, civilian.Home.transform.position);
        agent.isStopped = false;
        agent.speed = civilian.WalkSpeed;

        if (!agent.pathPending && agent.remainingDistance < 2f)
        {
            return Node.Status.Success;
        }

        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }


}
