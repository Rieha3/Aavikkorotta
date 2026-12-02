using UnityEngine;
using UnityEngine.AI;

public class IdleStrategyGuard : IStrategy
{
    private Guard guard;
    private Transform idleSpot;
    private NavMeshAgent agent;

    public IdleStrategyGuard(Guard guard, Transform idleSpot, NavMeshAgent agent)
    {
        this.guard = guard;
        this.idleSpot = idleSpot;
        this.agent = agent;
    }
    public Node.Status Process()
    {
        if (guard.GetState() != NPC_State.Calm)
        {
            guard.Animations.SetLoiter(false);
            return Node.Status.Success;
        }

        if (idleSpot != null)
        {
            Tools.SetMoveDestination(agent, idleSpot.position);
            agent.isStopped = false;
            agent.speed = guard.PatrolSpeed;
        }
        if (agent.remainingDistance > 0.1f)
        {
            guard.Animations.SetLoiter(false);
            agent.updateRotation = true;
            agent.isStopped = false;
            return Node.Status.Running;
        }
        else if (idleSpot != null && agent.remainingDistance < 0.25f)
        {
            agent.updateRotation = false;
            guard.transform.rotation = idleSpot.rotation;
            guard.Animations.SetLoiter(true);
            agent.isStopped = true;
            return Node.Status.Running;
        }
        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return guard.gameObject;
    }
}
