using UnityEngine;
using UnityEngine.AI;

public class CowerStrategy : IStrategy
{
    private Civilian civilian;
    private NavMeshAgent agent;
    public CowerStrategy(Civilian civilian, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        if(civilian.GetState() == NPC_State.Alert)
        {
            agent.isStopped = true;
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
