using UnityEngine;
using UnityEngine.AI;

public class HuhStrategy : IStrategy
{
    private NavMeshAgent agent;
    private Guard guard;
    float countdown = 0.4f;

    public HuhStrategy(NavMeshAgent agent, Guard guard)
    {
        this.guard = guard;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        agent.SetDestination(agent.transform.position);

        guard.Animations.SetLoiter(false);
       
        if(guard.PlayerDetected())
        {
            agent.isStopped = false;
            return Node.Status.Failure;
        }
        if(countdown > 0)
        {
            countdown -= Time.deltaTime;
            agent.isStopped = true;
            return Node.Status.Running;
        }
        countdown = 1f;
        guard.ChangeAlertState(NPC_State.Cautious, false);
        return Node.Status.Success;
    }
    public GameObject GetEntity()
    {
        return guard.gameObject;
    }
}
