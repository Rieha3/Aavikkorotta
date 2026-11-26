using System.Threading;
using UnityEngine;
using UnityEngine.AI;

public class PatrolStrategy : IStrategy
{
    private readonly Guard guard;
    private readonly NavMeshAgent agent;
    private int currentWaypointIndex;

    private float timer = 0;

    // float loiterTimeAtWaypoint?

    public PatrolStrategy(Guard guard, NavMeshAgent agent)
    {
        this.guard = guard;
        this.agent = agent;
    }

    public Node.Status Process()
    {
        if(guard.PatrolWaypoints.Count == 0)
        {
            return Node.Status.Failure;
        }
        if (!agent.isOnNavMesh)
        {
            return Node.Status.Failure;
        }

        if (currentWaypointIndex == guard.PatrolWaypoints.Count)
            return Node.Status.Success;


        //Debug.Log("Patrolling: Current waypoint: " + patrolWaypoints[currentWaypointIndex].name);
        Transform target = guard.PatrolWaypoints[currentWaypointIndex];
        agent.isStopped = false;
        agent.speed = guard.PatrolSpeed;
        agent.updateRotation = true;

        Tools.SetMoveDestination(agent, target.position);

        //entity.LookAt(target, Vector3.up);

        if(!agent.pathPending && agent.remainingDistance < 0.3f)
        {
            if(timer < guard.PatrolWaypointLoiterTime)
            {
                timer += Time.deltaTime;
                agent.isStopped = true;
                return Node.Status.Running;
            }
            else if(timer >=  guard.PatrolWaypointLoiterTime)
            {
                timer = 0;
                currentWaypointIndex++;
                agent.isStopped = false;
                return Node.Status.Running;
            }


            //Debug.Log("Patrolling: Next Waypoint - Index: " + currentWaypointIndex);
            //Debug.Log("Patrolling: Change Waypoint - Path Calculated: " +  isPathCalculated);
        }

        //if (agent.path.status == NavMeshPathStatus.PathComplete)
        //    isPathCalculated = true;

        //Debug.Log("Patrolling: Path Calculated: " + isPathCalculated);
        return Node.Status.Running;
    }

    public GameObject GetEntity()
    {
        return guard.gameObject;
    }
    public void Reset() => currentWaypointIndex = 0;
}
