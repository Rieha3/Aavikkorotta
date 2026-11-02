using UnityEngine;
using UnityEngine.AI;

public class IdleStrategy : IStrategy
{


    public IdleStrategy(Transform entity, NavMeshAgent navMeshAgent)
    {

    }

    public Node.Status Process()
    {
        return Node.Status.Running;
    }
}
