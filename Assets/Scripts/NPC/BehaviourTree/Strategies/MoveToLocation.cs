using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;
using static UnityEditorInternal.ReorderableList;

public class MoveToLocation : IStrategy
{
    private readonly Transform entity;
    private readonly NavMeshAgent agent;
    private readonly Func<Vector3> location;
    private readonly float patrolSpeed;
    private readonly Guard guard;

    // float loiterTimeAtWaypoint?

    public MoveToLocation(Transform entity, NavMeshAgent agent, Func<Vector3> location, float patrolSpeed, Guard guard)
    {
        this.entity = entity;
        this.agent = agent;
        this.location = location; 
        this.patrolSpeed = patrolSpeed;
        this.guard = guard;
    }

    public Node.Status Process()
    {
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        SetMoveDestination();

        if (guard.PlayerDetected())
        {
            return Node.Status.Failure;
        }

        if (!agent.pathPending && agent.remainingDistance < 0.3f)
        {
            return Node.Status.Success;
        }
        agent.isStopped = false;
        return Node.Status.Running;
    }

    public void SetMoveDestination()
    {
        NavMeshPath path = new NavMeshPath();

        Debug.Log("Move To Location: " + GetLocation());

        if (agent.CalculatePath(GetLocation(), path))
        {
            if (path.status == NavMeshPathStatus.PathPartial)
            {
                agent.SetDestination(path.corners[path.corners.Length - 1]);
                Debug.Log("Move To Location: " + path.corners[path.corners.Length - 1]);
            }
            else
            {
                agent.SetDestination(GetLocation());
            }
        }
    }
    public GameObject GetEntity()
    {
        return entity.gameObject;
    }
    private Vector3 GetLocation() => location();
}