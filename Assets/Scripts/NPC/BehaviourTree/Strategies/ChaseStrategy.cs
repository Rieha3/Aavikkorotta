using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public class ChaseStrategy : IStrategy
{
    private readonly Transform entity;
    private readonly NavMeshAgent agent;
    private readonly Transform moveTarget;
    private readonly float chaseSpeed;
    private readonly float attackRange;
    Func<bool> aggro;
    // float loiterTimeAtWaypoint?

    public ChaseStrategy(Transform entity, NavMeshAgent agent, Transform moveTarget, float chaseSpeed, Func<bool> aggro, float attackRange)
    {
        this.entity = entity;
        this.agent = agent;
        this.chaseSpeed = chaseSpeed;
        this.moveTarget = moveTarget;
        this.aggro = aggro;
        this.attackRange = attackRange; 
    }

    private bool StopChase() => !aggro();

    public Node.Status Process()
    {
        if (!agent.isOnNavMesh)
        {
            return Node.Status.Failure;
        }

        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.updateRotation = true;
        


        SetMoveDestination();

        //Look(agent.velocity);


        //entity.LookAt(target, Vector3.up);

        if (!agent.pathPending && agent.remainingDistance < attackRange)
        {
            agent.isStopped = true;
            Debug.Log("Chase Success");
            return Node.Status.Success;
        }
        if (StopChase())
        {
            entity.GetComponent<Guard>().ChangeAlertState(NPC_State.Calm, true);
            return Node.Status.Failure;
        }
        return Node.Status.Running;
    }

    public void SetMoveDestination()
    {
        NavMeshPath path = new NavMeshPath();
        if (agent.CalculatePath(moveTarget.position, path))
        {
            if (path.status == NavMeshPathStatus.PathPartial)
            {
                agent.SetDestination(path.corners[path.corners.Length - 1]);
            }
            else
            {
                agent.SetDestination(moveTarget.position);
            }
        }
    }

    private void LerpRotation(Vector3 targetPos, float speed)
    {
        if (targetPos == Vector3.zero)
            return;

        Vector3 lookPoint = targetPos;
        //lookPoint.y = 0;
        Quaternion lookOnLook = Quaternion.LookRotation(lookPoint - entity.transform.position, Vector3.up);
        Quaternion targetRotation = Quaternion.Euler(0, lookOnLook.eulerAngles.y, 0);

        if (entity.transform.rotation == lookOnLook)
            return;


        //Quaternion lookOnLook2 = Quaternion.LookRotation(targetTransform.position - playerHeadRotationPoint.transform.position);

        entity.transform.rotation = Quaternion.Slerp(entity.transform.rotation, targetRotation, Time.deltaTime * speed);
        //playerHeadRotationPoint.transform.rotation = Quaternion.Slerp(playerHeadRotationPoint.transform.rotation, lookOnLook2, Time.deltaTime * lerpSpeed);
    }

    private void Look(Vector3 targetPos)
    {
        Vector3 lookVector = targetPos - entity.transform.position;
        lookVector.y = 0;
        Quaternion lookRotation = Quaternion.LookRotation(lookVector);
        entity.transform.rotation = lookRotation;
    }

    public GameObject GetEntity()
    {
        return entity.gameObject;
    }
}
