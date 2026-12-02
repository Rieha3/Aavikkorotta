using UnityEngine;
using UnityEngine.AI;

public class IdleStrategyCivilian : IStrategy
{
    private Civilian civilian;
    private Transform idleSpot;
    private NavMeshAgent agent;
    private float chanceToEndIdle = 66f;
    private float stopIdleTime = 2f;
    private float timer = 0;
    public IdleStrategyCivilian(Civilian civilian, Transform idleSpot, NavMeshAgent agent)
    {
        this.civilian = civilian;
        this.idleSpot = idleSpot;
        this.agent = agent;
    }
    public Node.Status Process()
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
                agent.isStopped = false;
                return Node.Status.Running;
            }
            else if (idleSpot != null && agent.remainingDistance < 0.25f)
            {
                agent.updateRotation = false;
                civilian.transform.rotation = idleSpot.rotation;
                civilian.animator.SetBool("isLoitering", true);
                civilian.animator.SetBool("isWalking", false);
                agent.isStopped = true;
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

        return Node.Status.Running;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
