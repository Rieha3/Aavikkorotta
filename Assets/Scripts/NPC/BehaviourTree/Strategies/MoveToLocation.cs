using UnityEngine;
using UnityEngine.AI;

public class MoveToLocation : IStrategy
{
    private readonly Transform entity;
    private readonly NavMeshAgent agent;
    private readonly Vector3 location;
    private readonly float patrolSpeed;

    // float loiterTimeAtWaypoint?

    public MoveToLocation(Transform entity, NavMeshAgent agent, Vector3 location, float patrolSpeed)
    {
        this.entity = entity;
        this.agent = agent;
        this.location = location;
        this.patrolSpeed = patrolSpeed;
    }

    public Node.Status Process()
    {
        //Debug.Log("Patrolling: Current waypoint: " + patrolWaypoints[currentWaypointIndex].name);

        agent.SetDestination(location);
        //entity.LookAt(target, Vector3.up);

        if (!agent.pathPending && agent.remainingDistance < 0.1f)
        {
            return Node.Status.Success;

            //Debug.Log("Patrolling: Next Waypoint - Index: " + currentWaypointIndex);
            //Debug.Log("Patrolling: Change Waypoint - Path Calculated: " +  isPathCalculated);
        }

        //if (agent.path.status == NavMeshPathStatus.PathComplete)
        //    isPathCalculated = true;

        //Debug.Log("Patrolling: Path Calculated: " + isPathCalculated);
        return Node.Status.Running;
    }
}
