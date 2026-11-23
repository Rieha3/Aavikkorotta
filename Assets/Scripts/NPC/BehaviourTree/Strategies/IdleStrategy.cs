using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.AI;

public class IdleStrategy : IStrategy
{
    private Transform entity;
    private NavMeshAgent agent;
    private float chanceToEndIdle = 66f;
    private float stopIdleTime = 2f;
    private float timer = 0;
    public IdleStrategy(Transform entity, NavMeshAgent agent)
    {
        this.entity = entity;
        this.agent = agent;
    }
    public Node.Status Process()
    {
        if(entity.TryGetComponent<Civilian>(out Civilian civilian))
        {
            if (civilian.IsInShoppingMode)
                return Node.Status.Failure;
            if(civilian.GetState() == NPC_State.Alert)
                return Node.Status.Failure;

            if(timer < stopIdleTime)
            {
                timer += Time.deltaTime;
                return Node.Status.Running;
            }
            else
            {
                timer = 0;
                if(Tools.RandomChanceSuccess(chanceToEndIdle) && civilian.AvailableLoiterAreas.Count != 0)
                {
                    civilian.SetShoppingMode(true);
                    return Node.Status.Success;
                }
            }
            agent.isStopped = true;
        }
        else if(entity.TryGetComponent<Guard>(out Guard guard))
        {
            timer += Time.deltaTime;
            if(timer > guard.IdleTime)
            {
                timer = 0;
                return Node.Status.Success;
            }

            if(guard.GetState() != NPC_State.Calm)
            {
                timer = 0;
                return Node.Status.Success;
            }
        }
        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return entity.gameObject;
    }
}
