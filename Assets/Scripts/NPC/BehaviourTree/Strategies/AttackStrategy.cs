using UnityEngine;
using UnityEngine.AI;

public class AttackStrategy : IStrategy
{
    NavMeshAgent agent;
    float countdown = 0.2f;

    public AttackStrategy(NavMeshAgent agent)
    {
        this.agent = agent;
    }

    public Node.Status Process()
    {

        agent.isStopped = true;
        if (countdown > 0)
        {
            countdown -= Time.deltaTime;

            return Node.Status.Running;
        }


        countdown = 0;
        return Node.Status.Failure;

    }
}
