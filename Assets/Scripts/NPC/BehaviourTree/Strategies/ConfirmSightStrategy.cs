using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public class ConfirmSightStrategy : IStrategy
{
    private Guard guard;
    Transform playerTransform;
    private NavMeshAgent agent;

    float countdown = 0.2f;

    public ConfirmSightStrategy(Guard guard, Transform playerTransform, NavMeshAgent agent)
    {
        this.playerTransform = playerTransform;
        this.guard = guard;
        this.agent = agent;
    }
    public Node.Status Process()
    {
        if(!agent.isOnNavMesh)
        {
            return Node.Status.Failure;
        }

        Vector3 direction = (playerTransform.position - guard.transform.position).normalized;
        agent.SetDestination(direction + guard.transform.position);

        Debug.Log("Countdown: " + countdown);
        if (countdown > 0)
        {
            countdown -= Time.deltaTime;
            return Node.Status.Running;
        }

        if(guard.CanSeePlayer())
        {
            countdown = 0.2f;
            guard.ChangeAlertState(NPC_State.Alert, true);
            return Node.Status.Success;
        }
        else
        {
            countdown = 0.2f;
            guard.ChangeAlertState(NPC_State.Calm, true);
            return Node.Status.Failure;
        }
    }
    public GameObject GetEntity()
    {
        return guard.gameObject;
    }
}
