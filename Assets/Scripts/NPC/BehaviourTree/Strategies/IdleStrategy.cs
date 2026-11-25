using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.AI;

public class IdleStrategy : IStrategy
{
    private Transform entity;
    private Transform idleSpot;
    private NavMeshAgent agent;
    private float chanceToEndIdle = 66f;
    private float stopIdleTime = 2f;
    private float timer = 0;
    public IdleStrategy(Transform entity, Transform idleSpot, NavMeshAgent agent)
    {
        this.entity = entity;
        this.idleSpot = idleSpot;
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

            if (idleSpot != null)
            {
                Tools.SetMoveDestination(agent, idleSpot.position);
                agent.isStopped = false;
                agent.speed = civilian.WalkSpeed;
                if (agent.remainingDistance > 0.1f)
                {
                    civilian.animator.SetBool("isLoitering", false);
                    civilian.animator.SetBool("isWalking", true);
                    agent.updateRotation = true;
                    return Node.Status.Running;
                }
                else if (idleSpot != null && agent.remainingDistance < 0.1f)
                {
                    agent.updateRotation = false;
                    entity.transform.rotation = idleSpot.rotation;
                    civilian.animator.SetBool("isLoitering", true);
                    civilian.animator.SetBool("isWalking", false);
                    return Node.Status.Running;
                }
            }
            if (timer < stopIdleTime)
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
            if(guard.GetState() != NPC_State.Calm)
            {
                timer = 0;
                guard.Animations.SetLoiter(false);
                return Node.Status.Success;
            }

            if(idleSpot != null)
            {
                Tools.SetMoveDestination(agent, idleSpot.position);
                agent.isStopped = false;
                agent.speed = guard.PatrolSpeed;
            }
            if(agent.remainingDistance > 0.1f)
            {
                guard.Animations.SetLoiter(false);
                agent.updateRotation = true;
                Debug.Log("WTF 1");
                return Node.Status.Running;
            }
            else if(idleSpot != null && agent.remainingDistance < 0.1f)
            {
                agent.updateRotation = false;
                entity.transform.rotation = idleSpot.rotation;
                guard.Animations.SetLoiter(true);
                Debug.Log("WTF 2");
                return Node.Status.Running;
            }
        }
        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return entity.gameObject;
    }
}
