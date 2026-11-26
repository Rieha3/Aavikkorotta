using UnityEngine;
using UnityEngine.AI;

public class MoveToTarget : IStrategy
{
    private readonly Transform entity;
    private readonly NavMeshAgent agent;
    private readonly Transform moveTarget;
    private readonly float patrolSpeed;

    // float loiterTimeAtWaypoint?

    public MoveToTarget(Transform entity, NavMeshAgent agent, Transform moveTarget, float patrolSpeed)
    {
        this.entity = entity;
        this.agent = agent;
        this.patrolSpeed = patrolSpeed;
        this.moveTarget = moveTarget;
    }
    public Node.Status Process()
    {
        //Debug.Log("Patrolling: Current waypoint: " + patrolWaypoints[currentWaypointIndex].name);
        agent.speed = patrolSpeed;

        agent.SetDestination(moveTarget.position);
        //entity.LookAt(target, Vector3.up);

        if (!agent.pathPending && agent.remainingDistance < 0.3f)
        {
            agent.isStopped = true;
            return Node.Status.Success;

            //Debug.Log("Patrolling: Next Waypoint - Index: " + currentWaypointIndex);
            //Debug.Log("Patrolling: Change Waypoint - Path Calculated: " +  isPathCalculated);
        }

        //if (agent.path.status == NavMeshPathStatus.PathComplete)
        //    isPathCalculated = true;

        //Debug.Log("Patrolling: Path Calculated: " + isPathCalculated);
        agent.isStopped = false;
        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return entity.gameObject;
    }
}
