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
        if (civilian.GetState() == NPC_State.Alert)
        {
            agent.isStopped = true;
            if (!civilian.animator.GetBool("isCowering"))
            {
                civilian.animator.SetBool("isCowering", true);
                civilian.animator.Play("Civilian_Cower");
            }
            return Node.Status.Running;
        }
        else
        {
            civilian.animator.SetBool("isCowering", false);
            civilian.animator.SetBool("isLoitering", true);
            return Node.Status.Success;
        }
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
