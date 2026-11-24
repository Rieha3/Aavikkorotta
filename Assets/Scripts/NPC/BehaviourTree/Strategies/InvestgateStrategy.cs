using System.IO;
using UnityEngine;
using UnityEngine.AI;

public class InvestgateStrategy : IStrategy
{
    private Guard guard;
    private NavMeshAgent agent;
    Vector3 susPos = Vector3.zero;


    private float investigateTimer = 0;
    private float switchSpotTimer = 999999999;



    public InvestgateStrategy(Guard guard, NavMeshAgent agent)
    {
        this.guard = guard;
        this.agent = agent;
    }
    public Node.Status Process()
    {
        agent.speed = guard.SuspicionSpeed;
        agent.updateRotation = true;

        guard.Animations.SetLoiter(false);
        if (guard.PlayerDetected())
        {
            investigateTimer = 0;
            switchSpotTimer = guard.SwitchInvestigateSpotTime;
            susPos = Vector3.zero;
            guard.ChangeAlertState(NPC_State.Alert, false);
            return Node.Status.Success;
        }

        if (guard.InvestigateTime > investigateTimer)
        {
            investigateTimer += Time.deltaTime;

            if(susPos != Vector3.zero && agent.remainingDistance > 0.3f)
            {
                agent.isStopped = false;
                return Node.Status.Running;
            }

            switchSpotTimer += Time.deltaTime;

            if(switchSpotTimer >= guard.SwitchInvestigateSpotTime)
            {
                agent.isStopped = true;
                susPos = Tools.GetRandomPointInCircle(guard.LastNoiseLocation(), guard.SuspicionDistance);
                Tools.SetMoveDestination(agent, susPos);

                if (agent.path.status == NavMeshPathStatus.PathInvalid || agent.path.status == NavMeshPathStatus.PathPartial)
                {
                    // INFINITE INVALID LOOP POSSIBLE!
                    susPos = Tools.GetRandomPointInCircle(guard.LastNoiseLocation(), guard.SuspicionDistance);
                    Tools.SetMoveDestination(agent, susPos);
                    return Node.Status.Running;
                }
                switchSpotTimer = 0;
            }

            return Node.Status.Running;
        }
        susPos = Vector3.zero;
        switchSpotTimer = guard.SwitchInvestigateSpotTime;
        investigateTimer = 0;
        guard.ChangeAlertState(NPC_State.Calm, true);
        return Node.Status.Failure;
    }
    public GameObject GetEntity()
    {
        return guard.gameObject;
    }
}
