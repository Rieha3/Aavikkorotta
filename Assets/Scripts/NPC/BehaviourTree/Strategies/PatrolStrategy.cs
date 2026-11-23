using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PatrolStrategy : IStrategy
{
    private readonly Transform entity;
    private readonly NavMeshAgent agent;
    private readonly List<Transform> patrolWaypoints;
    private readonly float patrolSpeed;
    private int currentWaypointIndex;

    // float loiterTimeAtWaypoint?

    public PatrolStrategy(Transform entity, NavMeshAgent agent, List<Transform> waypoints, float patrolSpeed)
    {
        this.entity = entity;
        this.agent = agent;
        this.patrolWaypoints = waypoints;
        this.patrolSpeed = patrolSpeed;
    }

    public Node.Status Process()
    {
        if(patrolWaypoints.Count == 0)
        {
            return Node.Status.Failure;
        }
        if (!agent.isOnNavMesh)
        {
            return Node.Status.Failure;
        }
        if (patrolWaypoints.Count == 0)
        {
            return Node.Status.Failure;
        }



        if (currentWaypointIndex == patrolWaypoints.Count)
            return Node.Status.Success;

        //Debug.Log("Patrolling: Current waypoint: " + patrolWaypoints[currentWaypointIndex].name);
        Transform target = patrolWaypoints[currentWaypointIndex];
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.updateRotation = true;
        agent.SetDestination(target.position);
        //entity.LookAt(target, Vector3.up);

        if(!agent.pathPending && agent.remainingDistance < 0.1f)
        {
            currentWaypointIndex++;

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
        return entity.gameObject;
    }
    public void Reset() => currentWaypointIndex = 0;
}
